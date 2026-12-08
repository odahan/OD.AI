using System.ClientModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace OD.AI;

/// <summary>Provides one independently owned chat client for an acquired target.</summary>
internal sealed class ProviderChatClient : IChatClient, IAsyncDisposable
{
    private readonly ResolvedTarget _target;
    private readonly IProviderTransport _transport;
    private readonly EventPump? _events;
    private readonly ChatClientMetadata _metadata;
    private readonly ChatSessionStatistics _statistics = new();
    private readonly object _lifetime = new();
    private readonly CancellationTokenSource _shutdown = new();
    private Task? _disposal;

    internal ProviderChatClient(ResolvedTarget target, IProviderTransport transport, EventPump? events)
    {
        _target = target;
        _events = events;
        _transport = transport;
        _metadata = new ChatClientMetadata(ProviderFactory.Name(target.Provider), target.Endpoint, target.Model);
    }

    /// <inheritdoc />
    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default) =>
        ReadUpdatesAsync(messages, options, stream: false, cancellationToken).ToChatResponseAsync(cancellationToken);

    /// <inheritdoc />
    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        ReadUpdatesAsync(messages, options, stream: true, cancellationToken);

    /// <inheritdoc />
    public object? GetService(Type serviceType, object? serviceKey = null)
    {
        if (serviceKey is not null)
            return null;

        if (serviceType == typeof(ChatSessionStatistics))
            return _statistics;

        return serviceType == typeof(ChatClientMetadata)
            ? _metadata
            : serviceType.IsInstanceOfType(this) ? this : null;
    }

    /// <inheritdoc />
    public void Dispose() => _ = StartDisposal();

    /// <inheritdoc />
    public ValueTask DisposeAsync() => new(StartDisposal());

    private Task StartDisposal()
    {
        lock (_lifetime)
            return _disposal ??= Task.Run(async () =>
            {
                var trace = new OperationTrace(_events, OdAiOperation.ReleaseClient);
                trace.Report(OdAiStage.Started);
                try
                {
                    try
                    {
                        await _shutdown.CancelAsync().ConfigureAwait(false);
                    }
                    finally
                    {
                        _transport.Dispose();
                        _shutdown.Dispose();
                    }
                    trace.Report(OdAiStage.Completed);
                }
                catch (Exception error)
                {
                    trace.ReportFailure(error);
                    throw;
                }
            });
    }

    /// <summary>Hops off the caller at entry, on subsequent iterator calls, and on early disposal.</summary>
    private async IAsyncEnumerable<ChatResponseUpdate> ReadUpdatesAsync(IEnumerable<ChatMessage> messages, ChatOptions? options,
        bool stream, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
        long started = Stopwatch.GetTimestamp();
        var trace = new OperationTrace(_events, OdAiOperation.Inference);
        trace.Report(OdAiStage.Started);
        CancellationTokenSource? deadline = null;
        IAsyncEnumerator<ProviderUpdate>? reader = null;
        CancellationToken shutdown = default;
        bool ended = false;
        bool sawText = false;
        OdAiStage outcome = OdAiStage.Failed;
        TimeSpan? firstText = null;
        long? inputTokens = null;
        long? outputTokens = null;
        long? totalTokens = null;

        try
        {
            try
            {
                lock (_lifetime)
                {
                    ObjectDisposedException.ThrowIf(_disposal is not null, this);
                    shutdown = _shutdown.Token;
                    deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, shutdown);
                }

                if (messages is null)
                    throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Supply the chat messages.");
                deadline.Token.ThrowIfCancellationRequested();
                deadline.CancelAfter(_target.Timeout);
                reader = _transport.ReadChatAsync(messages, options, stream, deadline.Token).GetAsyncEnumerator();
            }
            catch (Exception error)
            {
                ended = true;
                if (error is OperationCanceledException)
                    outcome = OdAiStage.Cancelled;
                trace.ReportFailure(error);
                throw;
            }

            while (true)
            {
                ChatResponseUpdate update;
                try
                {
                    deadline.Token.ThrowIfCancellationRequested();
                    if (!await reader.MoveNextAsync().ConfigureAwait(false))
                        throw new OdAiException(OdAiErrorKind.IncompleteResponse, "The provider response ended before completion.");

                    deadline.Token.ThrowIfCancellationRequested();
                    ProviderUpdate chunk = reader.Current;
                    update = chunk.Update;
                    foreach (AIContent content in update.Contents)
                    {
                        if (content is UsageContent usage)
                        {
                            inputTokens = usage.Details.InputTokenCount ?? inputTokens;
                            outputTokens = usage.Details.OutputTokenCount ?? outputTokens;
                            totalTokens = usage.Details.TotalTokenCount ?? totalTokens;
                        }
                    }

                    if (!sawText && !string.IsNullOrEmpty(update.Text))
                    {
                        sawText = true;
                        if (stream)
                            firstText = Stopwatch.GetElapsedTime(started);
                        trace.Report(OdAiStage.FirstVisibleText);
                    }

                    if (chunk.IsTerminal)
                    {
                        ended = true;
                        outcome = OdAiStage.Completed;
                        _statistics.Record(outcome, Stopwatch.GetElapsedTime(started), firstText,
                            inputTokens, outputTokens, totalTokens);
                        trace.Report(OdAiStage.Completed);
                    }
                }
                catch (Exception error)
                {
                    ended = true;
                    if (error is OperationCanceledException && deadline.IsCancellationRequested &&
                        !cancellationToken.IsCancellationRequested && !shutdown.IsCancellationRequested)
                    {
                        OdAiException timeout = new(OdAiErrorKind.Timeout, "The provider operation exceeded its deadline.");
                        trace.ReportFailure(timeout);
                        throw timeout;
                    }

                    if (error is JsonException or NotSupportedException)
                    {
                        OdAiException invalid = new(OdAiErrorKind.InvalidResponse, "The provider returned an invalid response.");
                        trace.ReportFailure(invalid);
                        throw invalid;
                    }

                    if (error is IOException or HttpRequestException or ClientResultException)
                    {
                        OdAiException failure = new(OdAiErrorKind.Transport, "The provider connection failed.");
                        trace.ReportFailure(failure);
                        throw failure;
                    }

                    if (error is OperationCanceledException)
                        outcome = OdAiStage.Cancelled;
                    trace.ReportFailure(error);
                    throw;
                }

                if (update.Contents.Count > 0 || update.FinishReason is not null || ended)
                {
                    yield return update;
                    await Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
                }

                if (ended)
                    yield break;
            }
        }
        finally
        {
            TimeSpan elapsed = Stopwatch.GetElapsedTime(started);
            await Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
            try
            {
                if (!ended)
                {
                    if (cancellationToken.IsCancellationRequested || shutdown.IsCancellationRequested)
                        outcome = OdAiStage.Cancelled;
                    else
                        outcome = OdAiStage.Interrupted;
                    trace.Report(outcome, outcome == OdAiStage.Cancelled ? OdAiErrorKind.Cancelled : null);
                }

                if (outcome != OdAiStage.Completed)
                    _statistics.Record(outcome, elapsed, firstText, inputTokens, outputTokens, totalTokens);

                if (reader is not null)
                    await reader.DisposeAsync().ConfigureAwait(false);
            }
            finally
            {
                deadline?.Dispose();
            }
        }
    }

}

