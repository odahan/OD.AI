using System.Text.Json;
using Microsoft.Extensions.AI;
using static OD.AI.OpenAiRequestOptions;

namespace OD.AI;

/// <summary>Maps the advanced Chat Completions contract for the qualified OpenAI model.</summary>
internal sealed record OpenAiExtendedChat(JsonElement? Schema, object? ResponseFormat, object? Tools,
    object? ToolChoice, bool? ParallelToolCalls, IReadOnlySet<string>? ToolNames)
{
    internal const string QualifiedModel = "gpt-5.4-mini-2026-03-17";
    private const int MaxInputImageBytes = 8_000_000;
    private const int MaxInputPdfBytes = 50_000_000;
    private static readonly JsonDocumentOptions StrictJson = new() { AllowDuplicateProperties = false };

    internal static bool Supports(ResolvedTarget target) =>
        target.Provider == ChatProvider.OpenAi && target.Model == QualifiedModel;

    internal static OpenAiExtendedChat Create(ChatOptions? options, bool stream, CancellationToken token)
    {
        var format = options?.ResponseFormat as ChatResponseFormatJson;
        bool hasTools = options?.Tools is { Count: > 0 };
        bool usesToolOptions = hasTools || options?.ToolMode is not null || options?.AllowMultipleToolCalls == true;
        if (stream && (format is not null || usesToolOptions))
            throw Invalid("Use a complete chat response for a JSON schema or function exchange.");
        if (format is not null && usesToolOptions)
            throw Invalid("Request a JSON schema and function tools in separate chat operations.");

        JsonElement? schema = null;
        object? responseFormat = null;
        if (format is not null)
        {
            if (format.Schema is not { ValueKind: JsonValueKind.Object } definition)
                throw Invalid("Provide an object JSON Schema for structured output.");
            string name = format.SchemaName ?? "response";
            if (!IsName(name))
                throw Invalid("The response schema name must contain 1 to 64 letters, digits, underscores, or hyphens.");
            schema = OpenAiStructuredSchema.Validate(definition, token);
            responseFormat = new { type = "json_schema", json_schema = new { name, description = format.SchemaDescription, schema = definition, strict = true } };
        }

        var toolNames = new HashSet<string>(StringComparer.Ordinal);
        List<object>? tools = hasTools ? [] : null;
        if (tools is not null)
        {
            foreach (AITool tool in options!.Tools!)
            {
                token.ThrowIfCancellationRequested();
                if (tool is not AIFunctionDeclaration function || !IsName(function.Name) || !toolNames.Add(function.Name) ||
                    function.JsonSchema.ValueKind != JsonValueKind.Object)
                    throw Invalid("Supply function declarations with unique names and object parameter schemas.");

                tools.Add(new { type = "function", function = new { function.Name, function.Description, parameters = function.JsonSchema } });
            }
        }

        object? choice = options?.ToolMode switch
        {
            null => null,
            AutoChatToolMode when hasTools => "auto",
            NoneChatToolMode => "none",
            RequiredChatToolMode { RequiredFunctionName: null } when hasTools => "required",
            RequiredChatToolMode { RequiredFunctionName: { } required } when toolNames.Contains(required) =>
                new { type = "function", function = new { name = required } },
            _ => throw Invalid("The requested tool mode does not match the supplied function declarations.")
        };
        if (!hasTools && options?.AllowMultipleToolCalls == true)
            throw Invalid("Declare a function before enabling multiple tool calls.");

        return new(schema, responseFormat, tools, choice, hasTools ? options?.AllowMultipleToolCalls : null,
            hasTools && options?.ToolMode is not NoneChatToolMode ? toolNames : null);
    }

    internal static List<object> MapUserContent(IList<AIContent> contents, ref long pdfBytes, CancellationToken token)
    {
        var parts = new List<object>(contents.Count);
        foreach (AIContent content in contents)
        {
            token.ThrowIfCancellationRequested();
            if (content is TextContent text)
            {
                parts.Add(new { type = "text", text = text.Text });
                continue;
            }

            if (content is not DataContent data)
                throw Invalid("Attach image or PDF bytes using DataContent.");
            string mediaType = data.MediaType.ToLowerInvariant();
            if (mediaType is not ("image/png" or "image/jpeg" or "application/pdf"))
                throw Invalid("The selected target accepts only PNG, JPEG, or PDF attachments.");

            ReadOnlyMemory<byte> bytes = data.Data;
            if (mediaType == "application/pdf")
            {
                pdfBytes += bytes.Length;
                if (pdfBytes >= MaxInputPdfBytes || !bytes.Span.StartsWith("%PDF-"u8))
                    throw Invalid("Supply valid PDF data below the 50 MB total request limit.");
                string name = data.Name ?? "document.pdf";
                if (string.IsNullOrWhiteSpace(name) || !name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) ||
                    name.Any(char.IsControl) || name.Contains('/') || name.Contains('\\'))
                    throw Invalid("A PDF attachment name must be a filename ending in .pdf.");
                parts.Add(new { type = "file", file = new { filename = name, file_data = DataUrl(bytes, mediaType) } });
            }
            else
            {
                if (bytes.Length > MaxInputImageBytes || !HasImageHeader(bytes.Span, mediaType))
                    throw Invalid("Supply a PNG or JPEG image matching its declared media type and within the 8 MB adapter limit.");
                parts.Add(new { type = "image_url", image_url = new { url = DataUrl(bytes, mediaType) } });
            }
        }
        return parts;
    }

    internal static object[] MapCalls(IEnumerable<FunctionCallContent> calls)
    {
        var mapped = new List<object>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (FunctionCallContent call in calls)
        {
            if (string.IsNullOrWhiteSpace(call.CallId) || !ids.Add(call.CallId) || !IsName(call.Name) ||
                call.Exception is not null || call.InformationalOnly)
                throw Invalid("Provide complete function calls with unique identifiers.");
            string arguments = Serialize(call.Arguments ?? new Dictionary<string, object?>());
            mapped.Add(new { id = call.CallId, type = "function", function = new { name = call.Name, arguments } });
        }
        return mapped.ToArray();
    }

    internal static string MapToolResult(FunctionResultContent result)
    {
        if (string.IsNullOrWhiteSpace(result.CallId) || result.Exception is not null)
            throw Invalid("Provide an explicit function result and a matching call identifier.");
        return result.Result is string text ? text : Serialize(result.Result);
    }

    internal static void ReadCalls(JsonElement tools, IReadOnlySet<string>? toolNames, IList<AIContent> contents, CancellationToken token)
    {
        if (tools.ValueKind != JsonValueKind.Array || tools.GetArrayLength() == 0 || toolNames is null)
            throw OpenAiChatResponse.Invalid();

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (JsonElement tool in tools.EnumerateArray())
        {
            token.ThrowIfCancellationRequested();
            string? id = OpenAiChatResponse.String(tool, "id");
            if (string.IsNullOrWhiteSpace(id) || !ids.Add(id) || OpenAiChatResponse.String(tool, "type") != "function" ||
                !OpenAiChatResponse.TryProperty(tool, "function", out JsonElement function) ||
                OpenAiChatResponse.String(function, "name") is not { } name || !toolNames.Contains(name) ||
                OpenAiChatResponse.String(function, "arguments") is not { } arguments)
                throw OpenAiChatResponse.Invalid();

            using JsonDocument document = JsonDocument.Parse(arguments, StrictJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                throw OpenAiChatResponse.Invalid();
            var parsed = document.RootElement.EnumerateObject().ToDictionary(
                property => property.Name, property => (object?)property.Value.Clone(), StringComparer.Ordinal);
            contents.Add(new FunctionCallContent(id, name, parsed));
        }
    }

    internal static void CheckStructuredResult(JsonElement schema, ChatResponseUpdate update, JsonElement message, CancellationToken token)
    {
        if (OpenAiChatResponse.String(message, "refusal") is { Length: > 0 } ||
            update.FinishReason != ChatFinishReason.Stop || string.IsNullOrWhiteSpace(update.Text))
            throw new OdAiException(OdAiErrorKind.InvalidResponse, "The provider did not complete a structured response.");

        OpenAiStructuredSchema.ValidateResult(schema, update.Text, token);
    }

    private static bool IsName(string name) =>
        name.Length is >= 1 and <= 64 && name.All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-');

    internal static bool HasImageHeader(ReadOnlySpan<byte> bytes, string mediaType) => mediaType == "image/png"
        ? bytes.Length > 8 && bytes[0] == 0x89 && bytes[1..8].SequenceEqual("PNG\r\n\x1a\n"u8)
        : bytes.Length >= 3 && bytes[0] == 0xff && bytes[1] == 0xd8 && bytes[2] == 0xff;

    private static string DataUrl(ReadOnlyMemory<byte> bytes, string mediaType) =>
        $"data:{mediaType};base64,{Convert.ToBase64String(bytes.Span)}";

    private static string Serialize(object? value)
    {
        try
        {
            return JsonSerializer.Serialize(value);
        }
        catch (Exception error) when (error is JsonException or NotSupportedException or ArgumentException)
        {
            throw Invalid("Function arguments and results must be JSON serializable.");
        }
    }
}
