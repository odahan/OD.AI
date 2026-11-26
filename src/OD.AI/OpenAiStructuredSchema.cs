using System.Globalization;
using System.Text.Json;

namespace OD.AI;

/// <summary>Validates the supported subset of strict OpenAI response schemas and applies it locally.</summary>
internal static class OpenAiStructuredSchema
{
    internal static JsonElement Validate(JsonElement definition, CancellationToken token)
    {
        if (OpenAiChatResponse.String(definition, "type") != "object" || definition.TryGetProperty("anyOf", out _))
            throw InvalidSchema();

        ValidateNode(definition, token);
        return definition.Clone();
    }

    internal static void ValidateResult(JsonElement schema, string text, CancellationToken token)
    {
        using JsonDocument document = JsonDocument.Parse(text, new JsonDocumentOptions { AllowDuplicateProperties = false });
        if (!Matches(schema, document.RootElement, token))
            throw new OdAiException(OdAiErrorKind.InvalidResponse, "The provider response does not conform to the requested JSON Schema.");
    }

    internal static bool Matches(JsonElement schema, JsonElement value, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (schema.TryGetProperty("anyOf", out JsonElement alternatives))
            return alternatives.EnumerateArray().Any(alternative => Matches(alternative, value, token));

        if (!schema.GetProperty("type").EnumerateTypes().Any(type => MatchesType(type, value)))
            return false;
        if (schema.TryGetProperty("enum", out JsonElement values) &&
            !values.EnumerateArray().Any(allowed => JsonElement.DeepEquals(allowed, value)))
            return false;
        if (value.ValueKind == JsonValueKind.Array)
            return value.EnumerateArray().All(item => Matches(schema.GetProperty("items"), item, token));
        if (value.ValueKind != JsonValueKind.Object)
            return true;

        JsonElement properties = schema.GetProperty("properties");
        return value.EnumerateObject().All(property =>
                properties.TryGetProperty(property.Name, out JsonElement child) && Matches(child, property.Value, token)) &&
            properties.EnumerateObject().All(property => value.TryGetProperty(property.Name, out _));
    }

    private static void ValidateNode(JsonElement schema, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (schema.ValueKind != JsonValueKind.Object)
            throw InvalidSchema();

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (JsonProperty keyword in schema.EnumerateObject())
        {
            if (!seen.Add(keyword.Name) || keyword.Name is not
                ("type" or "description" or "title" or "properties" or "required" or "additionalProperties" or "items" or "enum" or "anyOf"))
                throw InvalidSchema();
            if (keyword.Name is "description" or "title" && keyword.Value.ValueKind != JsonValueKind.String)
                throw InvalidSchema();
        }

        if (schema.TryGetProperty("anyOf", out JsonElement alternatives))
        {
            if (seen.Any(keyword => keyword is not ("anyOf" or "description" or "title")) ||
                alternatives.ValueKind != JsonValueKind.Array || alternatives.GetArrayLength() == 0)
                throw InvalidSchema();
            foreach (JsonElement alternative in alternatives.EnumerateArray())
                ValidateNode(alternative, token);
            return;
        }

        if (!schema.TryGetProperty("type", out JsonElement type))
            throw InvalidSchema();
        string?[] types = type.EnumerateTypes().ToArray();
        if (types.Length is < 1 or > 2 || types.Distinct().Count() != types.Length ||
            types.Length == 2 && !types.Contains("null") ||
            types.Any(name => name is not ("object" or "array" or "string" or "integer" or "number" or "boolean" or "null")))
            throw InvalidSchema();

        if (types.Contains("object"))
            ValidateObject(schema, token);
        else if (seen.Contains("properties") || seen.Contains("required") || seen.Contains("additionalProperties"))
            throw InvalidSchema();

        if (types.Contains("array"))
        {
            if (!schema.TryGetProperty("items", out JsonElement items))
                throw InvalidSchema();
            ValidateNode(items, token);
        }
        else if (seen.Contains("items"))
            throw InvalidSchema();

        if (schema.TryGetProperty("enum", out JsonElement values) &&
            (values.ValueKind != JsonValueKind.Array || values.GetArrayLength() == 0 ||
                values.EnumerateArray().Any(value => value.ValueKind is JsonValueKind.Array or JsonValueKind.Object ||
                    !types.Any(name => MatchesType(name, value)))))
            throw InvalidSchema();
    }

    private static void ValidateObject(JsonElement schema, CancellationToken token)
    {
        if (!schema.TryGetProperty("properties", out JsonElement properties) || properties.ValueKind != JsonValueKind.Object ||
            !schema.TryGetProperty("required", out JsonElement required) || required.ValueKind != JsonValueKind.Array ||
            !schema.TryGetProperty("additionalProperties", out JsonElement extra) || extra.ValueKind != JsonValueKind.False)
            throw InvalidSchema();

        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (JsonProperty property in properties.EnumerateObject())
        {
            if (!names.Add(property.Name))
                throw InvalidSchema();
            ValidateNode(property.Value, token);
        }
        foreach (JsonElement name in required.EnumerateArray())
        {
            if (name.ValueKind != JsonValueKind.String || !names.Remove(name.GetString()!))
                throw InvalidSchema();
        }
        if (names.Count != 0)
            throw InvalidSchema();
    }

    private static bool MatchesType(string? name, JsonElement value) => name switch
    {
        "object" => value.ValueKind == JsonValueKind.Object,
        "array" => value.ValueKind == JsonValueKind.Array,
        "string" => value.ValueKind == JsonValueKind.String,
        "number" => value.ValueKind == JsonValueKind.Number,
        "integer" => value.ValueKind == JsonValueKind.Number && IsInteger(value.GetRawText().AsSpan()),
        "boolean" => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
        "null" => value.ValueKind == JsonValueKind.Null,
        _ => false
    };

    /// <summary>Checks the numeric value before any floating-point conversion can round away a fractional part.</summary>
    private static bool IsInteger(ReadOnlySpan<char> number)
    {
        int exponentStart = number.IndexOfAny('e', 'E');
        var significand = exponentStart < 0 ? number : number[..exponentStart];
        int decimalPoint = significand.IndexOf('.');
        var digits = significand.TrimEnd('0');
        if (digits is "" or "-" or "0." or "-0.")
            return true;

        int fractionDigits = decimalPoint < 0 ? 0 : Math.Max(0, digits.Length - decimalPoint - 1);
        int wholeDigits = decimalPoint < 0 ? significand.Length : decimalPoint;
        int trailingWholeZeros = fractionDigits == 0 ? Math.Max(0, wholeDigits - digits.TrimEnd('.').TrimEnd('0').Length) : 0;
        if (exponentStart < 0)
            return fractionDigits == 0;
        var exponent = number[(exponentStart + 1)..];
        if (!long.TryParse(exponent, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long shift))
            return exponent[0] != '-';
        return shift >= fractionDigits - trailingWholeZeros;
    }

    private static IEnumerable<string?> EnumerateTypes(this JsonElement type) => type.ValueKind switch
    {
        JsonValueKind.String => [type.GetString()],
        JsonValueKind.Array => type.EnumerateArray().Select(item => item.ValueKind == JsonValueKind.String ? item.GetString() : null),
        _ => []
    };

    private static OdAiException InvalidSchema() =>
        OpenAiRequestOptions.Invalid("Supply a supported strict JSON Schema with required properties and additionalProperties set to false.");
}
