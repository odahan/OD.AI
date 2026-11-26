using Microsoft.Extensions.AI;

namespace OD.AI;

/// <summary>Isolates provider-specific operations from client lifetime and diagnostic delivery.</summary>
internal interface IProviderTransport : IDisposable
{
    Task<bool> TestConnectionAsync(CancellationToken cancellationToken);
    Task<ModelCatalogue> GetModelCatalogueAsync(CancellationToken cancellationToken);
    IAsyncEnumerable<ProviderUpdate> ReadChatAsync(IEnumerable<ChatMessage> messages, ChatOptions? options,
        bool stream, CancellationToken cancellationToken);
}

/// <summary>Provides a standard update and tells the client when the provider has completed.</summary>
internal sealed record ProviderUpdate(ChatResponseUpdate Update, bool IsTerminal);

