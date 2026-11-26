using System.Net;
using System.Text.Json;

namespace OD.AI;

/// <summary>Reranks text documents on one explicitly selected destination and model.</summary>
public sealed class RerankClient : IAsyncDisposable
{
    private readonly string _model;
    private readonly ProviderHttpClient _transport;

    internal RerankClient(ResolvedTarget target, Func<HttpMessageHandler> handlerFactory,
        OdAiCredentialResolver? resolver, EventPump? events)
    {
        if (target.Provider != ChatProvider.Cohere)
            throw new OdAiException(OdAiErrorKind.CapabilityUnsupported, "The selected provider has no OD.AI reranking adapter.");

        _model = target.Model;
        _transport = new ProviderHttpClient(target, handlerFactory, resolver, events,
            "v2/rerank", OdAiOperation.Rerank, OdAiOperation.ReleaseRerankClient);
    }

    /// <summary>Returns the provider's ranked results in their original order.</summary>
    /// <param name="query">The text query to rank against.</param>
    /// <param name="documents">Candidate documents with unique, case-sensitive identifiers.</param>
    /// <param name="limit">A positive result limit, or null to rank all candidates.</param>
    /// <param name="cancellationToken">Cancels validation, credential resolution, or the request.</param>
    public Task<IReadOnlyList<RerankedDocument>> RerankAsync(string query, IReadOnlyList<RerankDocument> documents,
        int? limit = null, CancellationToken cancellationToken = default) =>
        _transport.RunAsync<IReadOnlyList<RerankedDocument>>(async token =>
        {
            ArgumentNullException.ThrowIfNull(documents);
            if (string.IsNullOrWhiteSpace(query) || limit is <= 0)
                throw InvalidInput("Supply a query and a positive result limit when specifying one.");

            RerankDocument[] candidates = Snapshot(documents, token);
            if (candidates.Length == 0)
                return Array.Empty<RerankedDocument>();

            int? topN = limit is int requested ? Math.Min(requested, candidates.Length) : null;
            var body = new RequestBody(_model, query, candidates.Select(candidate => candidate.Text).ToArray(), topN);
            using JsonDocument response = await _transport.PostAsync(body, ClassifyFailureAsync, token).ConfigureAwait(false);
            return ReadResults(response.RootElement, candidates, topN, token);
        }, cancellationToken);

    /// <summary>Cancels active ranking operations and releases the transport off the caller thread.</summary>
    public ValueTask DisposeAsync() => _transport.DisposeAsync();

    private static RerankDocument[] Snapshot(IReadOnlyList<RerankDocument> documents, CancellationToken token)
    {
        var candidates = new List<RerankDocument>(documents.Count);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (RerankDocument document in documents)
        {
            token.ThrowIfCancellationRequested();
            if (document is null || string.IsNullOrWhiteSpace(document.Id) || string.IsNullOrWhiteSpace(document.Text))
                throw InvalidInput("Each candidate requires a nonempty identifier and text.");
            if (!ids.Add(document.Id))
                throw InvalidInput("Candidate identifiers must be unique.");
            candidates.Add(document);
        }
        return candidates.ToArray();
    }

    private static IReadOnlyList<RerankedDocument> ReadResults(JsonElement root, RerankDocument[] candidates,
        int? limit, CancellationToken token)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("results", out JsonElement results) ||
            results.ValueKind != JsonValueKind.Array)
            throw InvalidResponse();

        int count = results.GetArrayLength();
        if (limit is int maximum ? count > maximum : count != candidates.Length)
            throw InvalidResponse();

        var ranked = new List<RerankedDocument>(count);
        var seen = new HashSet<int>();
        foreach (JsonElement item in results.EnumerateArray())
        {
            token.ThrowIfCancellationRequested();
            if (item.ValueKind != JsonValueKind.Object ||
                !item.TryGetProperty("index", out JsonElement position) || position.ValueKind != JsonValueKind.Number ||
                !position.TryGetInt32(out int index) || index < 0 || index >= candidates.Length || !seen.Add(index) ||
                !item.TryGetProperty("relevance_score", out JsonElement relevance) || relevance.ValueKind != JsonValueKind.Number ||
                !relevance.TryGetDouble(out double score) || !(score >= 0 && score <= 1))
                throw InvalidResponse();

            ranked.Add(new RerankedDocument(candidates[index].Id, score));
        }
        return ranked.AsReadOnly();
    }

    private static Task<OdAiException> ClassifyFailureAsync(HttpResponseMessage response, CancellationToken _) =>
        Task.FromResult(response.StatusCode switch
        {
            (HttpStatusCode)498 => new OdAiException(OdAiErrorKind.AccessDenied, "The provider denied API access.", response.StatusCode),
            HttpStatusCode.MethodNotAllowed or HttpStatusCode.NotImplemented =>
                new(OdAiErrorKind.CapabilityUnsupported, "The provider does not expose the reranking route.", response.StatusCode),
            _ => OpenAiChatResponse.Error(null, response.StatusCode)
        });

    private static OdAiException InvalidInput(string message) => new(OdAiErrorKind.InvalidConfiguration, message);

    private static OdAiException InvalidResponse() =>
        new(OdAiErrorKind.InvalidResponse, "The provider returned an invalid reranking response.");

    private sealed record RequestBody(string Model, string Query, string[] Documents, int? TopN);
}

/// <summary>A text candidate and its caller-assigned identifier.</summary>
/// <param name="Id">The identifier to return when the candidate is ranked.</param>
/// <param name="Text">The candidate text to send to the provider.</param>
public sealed record RerankDocument(string Id, string Text);

/// <summary>A matched candidate in the returned ranking.</summary>
/// <param name="Id">The original candidate identifier.</param>
/// <param name="RelevanceScore">The score reported by the selected provider.</param>
public sealed record RerankedDocument(string Id, double RelevanceScore);
