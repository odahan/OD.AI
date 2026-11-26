using System.Globalization;
using System.Net;
using System.Text.Json;

namespace OD.AI;

/// <summary>Requests typed System One decisions on one explicitly selected provider and model.</summary>
public sealed class DecisionClient : IAsyncDisposable
{
    private const string QuestionName = "decision";
    private readonly ResolvedTarget _target;
    private readonly ProviderHttpClient _transport;

    internal DecisionClient(ResolvedTarget target, Func<HttpMessageHandler> handlerFactory,
        OdAiCredentialResolver? resolver, EventPump? events)
    {
        if (target.Provider is not (ChatProvider.TypeSafe or ChatProvider.Ollama))
            throw new OdAiException(OdAiErrorKind.CapabilityUnsupported, "The selected provider has no OD.AI decision adapter.");

        _target = target;
        _transport = new ProviderHttpClient(target, handlerFactory, resolver, events,
            "v1/systemone", OdAiOperation.Decide, OdAiOperation.ReleaseDecisionClient);
    }

    /// <summary>Chooses among exact option keys and their descriptions.</summary>
    public Task<ChoiceDecision> ChooseAsync(string state, string instructions, IReadOnlyDictionary<string, string> options,
        CancellationToken cancellationToken = default) =>
        _transport.RunAsync(async token =>
        {
            ArgumentNullException.ThrowIfNull(options);
            var criteria = new Dictionary<string, string>(options, StringComparer.Ordinal);
            int minimum = _target.Provider == ChatProvider.Ollama ? 2 : 1;
            int maximum = _target.Provider == ChatProvider.Ollama ? 26 : 255;
            if (criteria.Count < minimum || criteria.Count > maximum ||
                criteria.Any(option => string.IsNullOrWhiteSpace(option.Key) || string.IsNullOrWhiteSpace(option.Value)))
                throw InvalidInput($"Supply {minimum} to {maximum} named options with descriptions.");

            using JsonDocument response = await SendAsync(state, new("choice", instructions, criteria), token).ConfigureAwait(false);
            (string model, JsonElement answer) = ReadAnswer(response.RootElement, "choice");
            string option = ReadString(answer, "choice");
            if (!criteria.ContainsKey(option))
                throw InvalidResponse();

            return new ChoiceDecision(model, option, ReadProbabilities(answer, criteria.Keys), ReadNumber(answer, "confidence", 1));
        }, cancellationToken);

    /// <summary>Returns the probability that the answer to the supplied question is affirmative.</summary>
    public Task<BinaryDecision> AskBinaryAsync(string state, string instructions, CancellationToken cancellationToken = default) =>
        _transport.RunAsync(async token =>
        {
            using JsonDocument response = await SendAsync(state, new("noul", instructions), token).ConfigureAwait(false);
            (string model, JsonElement answer) = ReadAnswer(response.RootElement, "noul");
            return new BinaryDecision(model, ReadNumber(answer, "noul", 1));
        }, cancellationToken);

    /// <summary>Scores the state against ordered criterion descriptions, from lowest to highest.</summary>
    public Task<ScoreDecision> ScoreAsync(string state, string instructions, IReadOnlyList<string> levels,
        CancellationToken cancellationToken = default) =>
        _transport.RunAsync(async token =>
        {
            ArgumentNullException.ThrowIfNull(levels);
            string[] criteria = levels.ToArray();
            int minimum = _target.Provider == ChatProvider.Ollama ? 2 : 1;
            if (criteria.Length < minimum || criteria.Length > 10 || criteria.Any(string.IsNullOrWhiteSpace))
                throw InvalidInput($"Supply {minimum} to 10 ordered score descriptions.");

            using JsonDocument response = await SendAsync(state, new("score", instructions, criteria), token).ConfigureAwait(false);
            (string model, JsonElement answer) = ReadAnswer(response.RootElement, "score");
            string[] keys = Enumerable.Range(0, criteria.Length).Select(index => index.ToString(CultureInfo.InvariantCulture)).ToArray();
            JsonElement legend = ReadProperty(answer, "legend", JsonValueKind.Object);
            if (legend.EnumerateObject().Count() != keys.Length)
                throw InvalidResponse();
            foreach (string key in keys)
                _ = ReadString(legend, key);

            var probabilities = ReadProbabilities(answer, keys);
            return new ScoreDecision(model, ReadNumber(answer, "score", criteria.Length - 1),
                Array.AsReadOnly(keys.Select(key => probabilities[key]).ToArray()), ReadNumber(answer, "confidence", 1));
        }, cancellationToken);

    /// <summary>Cancels active decisions and releases the transport off the caller thread.</summary>
    public ValueTask DisposeAsync() => _transport.DisposeAsync();

    private async Task<JsonDocument> SendAsync(string state, Question question, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(state) || string.IsNullOrWhiteSpace(question.Instructions))
            throw InvalidInput("Supply text for both the decision state and the question instructions.");

        return await _transport.PostAsync(new RequestBody(_target.Model, state, new() { [QuestionName] = question }),
            ClassifyFailureAsync, token).ConfigureAwait(false);
    }

    private async Task<OdAiException> ClassifyFailureAsync(HttpResponseMessage response, CancellationToken token)
    {
        HttpStatusCode status = response.StatusCode;
        if (status == HttpStatusCode.PaymentRequired)
            return new(OdAiErrorKind.QuotaExceeded, "The decision provider requires available credits.", status);

        if (_target.Provider == ChatProvider.Ollama && status is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
        {
            try
            {
                await using Stream body = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
                using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: token).ConfigureAwait(false);
                if (document.RootElement.ValueKind == JsonValueKind.Object &&
                    document.RootElement.TryGetProperty("error", out JsonElement error) && error.ValueKind == JsonValueKind.String)
                {
                    string message = error.GetString()!;
                    if (status == HttpStatusCode.NotFound && message.StartsWith("model ", StringComparison.OrdinalIgnoreCase))
                        return new(OdAiErrorKind.ModelNotFound, "The Ollama decision model was not found.", status);
                    if (status == HttpStatusCode.BadRequest &&
                        (message.EndsWith("does not support System One scoring", StringComparison.OrdinalIgnoreCase) ||
                         message.Equals("System One requires a local decision model", StringComparison.OrdinalIgnoreCase)))
                        return Unsupported(status);
                }
            }
            catch (JsonException)
            {
                // A server without the route can return a plain HTTP 404.
            }
        }

        return status is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed or HttpStatusCode.NotImplemented
            ? Unsupported(status)
            : OpenAiChatResponse.Error(null, status);
    }

    private static (string Model, JsonElement Answer) ReadAnswer(JsonElement root, string type)
    {
        string model = ReadString(root, "model");
        JsonElement answers = ReadProperty(root, "answers", JsonValueKind.Object);
        JsonElement answer = ReadProperty(answers, QuestionName, JsonValueKind.Object);
        if (answers.EnumerateObject().Count() != 1 || ReadString(answer, "type") != type)
            throw InvalidResponse();
        return (model, answer);
    }

    private static IReadOnlyDictionary<string, double> ReadProbabilities(JsonElement answer, ICollection<string> keys)
    {
        JsonElement values = ReadProperty(answer, "probabilities", JsonValueKind.Object);
        if (values.EnumerateObject().Count() != keys.Count)
            throw InvalidResponse();

        var probabilities = new Dictionary<string, double>(keys.Count, StringComparer.Ordinal);
        foreach (string key in keys)
            probabilities.Add(key, ReadNumber(values, key, 1));
        return probabilities.AsReadOnly();
    }

    private static string ReadString(JsonElement value, string name)
    {
        string? result = ReadProperty(value, name, JsonValueKind.String).GetString();
        return !string.IsNullOrWhiteSpace(result) ? result : throw InvalidResponse();
    }

    private static double ReadNumber(JsonElement value, string name, double maximum)
    {
        JsonElement property = ReadProperty(value, name, JsonValueKind.Number);
        return property.TryGetDouble(out double number) && number >= 0 && number <= maximum
            ? number : throw InvalidResponse();
    }

    private static JsonElement ReadProperty(JsonElement value, string name, JsonValueKind kind) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out JsonElement property) && property.ValueKind == kind
            ? property : throw InvalidResponse();

    private static OdAiException InvalidInput(string message) => new(OdAiErrorKind.InvalidConfiguration, message);

    private static OdAiException InvalidResponse() =>
        new(OdAiErrorKind.InvalidResponse, "The provider returned an invalid System One response.");

    private static OdAiException Unsupported(HttpStatusCode status) =>
        new(OdAiErrorKind.CapabilityUnsupported, "System One is unavailable for the selected destination or model.", status);

    private sealed record RequestBody(string Model, string State, Dictionary<string, Question> Questions);

    private sealed record Question(string Type, string Instructions, object? Criteria = null);
}
