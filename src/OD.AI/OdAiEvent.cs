using System.Diagnostics;
using System.Threading.Channels;

namespace OD.AI;

/// <summary>Provides content-free diagnostic data for a single operation.</summary>
/// <param name="OperationId">The correlation ID shared by events from one operation.</param>
/// <param name="Operation">The operation that produced the event.</param>
/// <param name="Stage">The stage reached by the operation.</param>
/// <param name="Elapsed">Elapsed time since the operation started.</param>
/// <param name="Error">A stable error category, when available.</param>
public sealed record OdAiEvent(Guid OperationId, OdAiOperation Operation, OdAiStage Stage,
    TimeSpan Elapsed, OdAiErrorKind? Error = null);

/// <summary>Identifies the source of a diagnostic event.</summary>
public enum OdAiOperation
{
    /// <summary>Saving a target under a memory alias.</summary>
    SaveMemoryProfile,
    /// <summary>Resolving a target and creating its chat client.</summary>
    AcquireClient,
    /// <summary>Checking provider reachability.</summary>
    TestConnection,
    /// <summary>Listing installed models.</summary>
    DiscoverModels,
    /// <summary>Requesting a complete or streamed chat response.</summary>
    Inference,
    /// <summary>Releasing a chat client and its transport.</summary>
    ReleaseClient,
    /// <summary>Checking target options without using a provider.</summary>
    ValidateTarget,
    /// <summary>Reading an explicitly persisted profile.</summary>
    LoadPersistentProfile,
    /// <summary>Writing an explicitly persisted profile.</summary>
    SavePersistentProfile,
    /// <summary>Reading the locally saved account authorization state.</summary>
    ReadAccountStatus,
    /// <summary>Authorizing a ChatGPT account.</summary>
    SignIn,
    /// <summary>Clearing a ChatGPT account session.</summary>
    SignOut,
    /// <summary>Acquiring a text embedding generator.</summary>
    AcquireEmbeddingGenerator,
    /// <summary>Checking the declared embedding capability.</summary>
    CheckEmbeddingCapability,
    /// <summary>Generating a batch of text embeddings.</summary>
    GenerateEmbeddings,
    /// <summary>Releasing a text embedding generator and its transport.</summary>
    ReleaseEmbeddingGenerator,
    /// <summary>Acquiring a guided decision client.</summary>
    AcquireDecisionClient,
    /// <summary>Checking the documented guided decision capability.</summary>
    CheckDecisionCapability,
    /// <summary>Requesting a guided decision.</summary>
    Decide,
    /// <summary>Releasing a guided decision client and its transport.</summary>
    ReleaseDecisionClient,
    /// <summary>Acquiring a document reranking client.</summary>
    AcquireRerankClient,
    /// <summary>Checking the documented reranking capability.</summary>
    CheckRerankCapability,
    /// <summary>Ranking documents against a query.</summary>
    Rerank,
    /// <summary>Releasing a document reranking client.</summary>
    ReleaseRerankClient,
    /// <summary>Acquiring a transcription or speech synthesis client.</summary>
    AcquireSpeechClient,
    /// <summary>Checking documented speech route capabilities.</summary>
    CheckSpeechCapabilities,
    /// <summary>Transcribing a recording.</summary>
    Transcribe,
    /// <summary>Synthesizing speech from text.</summary>
    SynthesizeSpeech,
    /// <summary>Releasing a speech client and its transport.</summary>
    ReleaseSpeechClient,
    /// <summary>Acquiring an image generation client.</summary>
    AcquireImageGenerationClient,
    /// <summary>Checking documented image generation support.</summary>
    CheckImageGenerationCapability,
    /// <summary>Generating an image from text.</summary>
    GenerateImage,
    /// <summary>Releasing an image generation client and its transport.</summary>
    ReleaseImageGenerationClient,
    /// <summary>Acquiring an explicit Ollama administration client.</summary>
    AcquireOllamaAdministration,
    /// <summary>Inspecting the Ollama engine or its models.</summary>
    InspectOllamaModels,
    /// <summary>Pulling a model into the Ollama engine.</summary>
    PullOllamaModel,
    /// <summary>Loading a model into Ollama memory.</summary>
    LoadOllamaModel,
    /// <summary>Requesting an Ollama model unload.</summary>
    UnloadOllamaModel,
    /// <summary>Releasing the Ollama administration transport.</summary>
    ReleaseOllamaAdministration,

    /// <summary>Acquires a native LM Studio administrator.</summary>
    AcquireLmStudioAdministration,
    /// <summary>Reads the LM Studio model catalogue.</summary>
    InspectLmStudioModels,
    /// <summary>Requests a new LM Studio download.</summary>
    DownloadLmStudioModel,
    /// <summary>Reads a known LM Studio download job.</summary>
    InspectLmStudioDownload,
    /// <summary>Loads an installed LM Studio model.</summary>
    LoadLmStudioModel,
    /// <summary>Unloads an LM Studio instance.</summary>
    UnloadLmStudioModel,
    /// <summary>Releases a native LM Studio administrator.</summary>
    ReleaseLmStudioAdministration
}

/// <summary>Identifies a transition during an operation.</summary>
public enum OdAiStage
{
    /// <summary>The operation started.</summary>
    Started,
    /// <summary>The first visible text was received.</summary>
    FirstVisibleText,
    /// <summary>The operation finished successfully.</summary>
    Completed,
    /// <summary>The consumer stopped enumerating a response before completion.</summary>
    Interrupted,
    /// <summary>The operation was cancelled.</summary>
    Cancelled,
    /// <summary>The configured timeout elapsed.</summary>
    TimedOut,
    /// <summary>The operation failed.</summary>
    Failed
}

/// <summary>Queues diagnostics without waiting for host code.</summary>
internal sealed class EventPump(Func<OdAiEvent, CancellationToken, ValueTask> sink, int capacity)
{
    private readonly Channel<OdAiEvent> _events = Channel.CreateBounded<OdAiEvent>(
        new BoundedChannelOptions(capacity) { SingleReader = false, FullMode = BoundedChannelFullMode.Wait });
    private readonly CancellationTokenSource _stop = new();
    private Task? _worker;
    private long _dropped;

    internal long Dropped => Interlocked.Read(ref _dropped);

    internal void Start() => _worker = Task.Run(DeliverAsync);

    internal void Publish(OdAiEvent value)
    {
        if (!_events.Writer.TryWrite(value))
            Interlocked.Increment(ref _dropped);
    }

    internal async Task StopAsync()
    {
        _events.Writer.TryComplete();
        using var grace = new CancellationTokenSource(TimeSpan.FromMilliseconds(250));
        try
        {
            await _worker!.WaitAsync(grace.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (grace.IsCancellationRequested)
        {
            // Host cancellation callbacks must not extend this wait.
            _ = SignalStopAsync();
            DiscardPending();
        }
    }

    private void DiscardPending()
    {
        while (_events.Reader.TryRead(out _))
            Interlocked.Increment(ref _dropped);
    }

    private async Task SignalStopAsync()
    {
        try
        {
            await _stop.CancelAsync().ConfigureAwait(false);
        }
        catch (AggregateException)
        {
            // Host cancellation callbacks are outside the inference path.
        }
    }

    private async Task DeliverAsync()
    {
        try
        {
            await foreach (OdAiEvent value in _events.Reader.ReadAllAsync(_stop.Token).ConfigureAwait(false))
            {
                try
                {
                    _stop.Token.ThrowIfCancellationRequested();
                    await sink(value, _stop.Token).ConfigureAwait(false);
                }
                catch (Exception)
                {
                    Interlocked.Increment(ref _dropped);
                }

                if (_stop.IsCancellationRequested)
                    break;
            }
        }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested)
        {
        }
        finally
        {
            DiscardPending();
        }
    }
}

/// <summary>Associates all emitted stages with one operation.</summary>
internal sealed class OperationTrace(EventPump? events, OdAiOperation operation)
{
    private readonly Guid _id = Guid.NewGuid();
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    internal void Report(OdAiStage stage, OdAiErrorKind? error = null) =>
        events?.Publish(new OdAiEvent(_id, operation, stage, _clock.Elapsed, error));

    internal void ReportFailure(Exception exception)
    {
        switch (exception)
        {
            case OperationCanceledException:
                Report(OdAiStage.Cancelled, OdAiErrorKind.Cancelled);
                break;
            case OdAiException { Kind: OdAiErrorKind.Timeout }:
                Report(OdAiStage.TimedOut, OdAiErrorKind.Timeout);
                break;
            default:
                Report(OdAiStage.Failed, (exception as OdAiException)?.Kind);
                break;
        }
    }
}

