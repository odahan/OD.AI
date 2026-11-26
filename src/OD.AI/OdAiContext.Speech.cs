namespace OD.AI;

public sealed partial class OdAiContext
{
    /// <summary>Acquires a transcription client for the given target without contacting the provider.</summary>
    public Task<SpeechTranscriber> CreateSpeechTranscriberAsync(ChatTarget target, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.AcquireSpeechClient,
            _ => Task.FromResult(AcquireTranscriber(ResolveProviderTarget(target))), cancellationToken);

    /// <summary>Acquires a transcription client for an in-memory profile.</summary>
    public Task<SpeechTranscriber> CreateSpeechTranscriberAsync(string alias, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.AcquireSpeechClient, _ => Task.FromResult(AcquireTranscriber(GetMemoryTarget(alias))), cancellationToken);

    /// <summary>Acquires a transcription client for an explicitly persisted profile.</summary>
    public Task<SpeechTranscriber> CreateSpeechTranscriberFromStoreAsync(string alias, CancellationToken cancellationToken = default) =>
        AcquireSpeechFromStoreAsync(alias, AcquireTranscriber, cancellationToken);

    /// <summary>Acquires a synthesis client for the given target without contacting the provider.</summary>
    public Task<SpeechSynthesizer> CreateSpeechSynthesizerAsync(ChatTarget target, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.AcquireSpeechClient,
            _ => Task.FromResult(AcquireSynthesizer(ResolveProviderTarget(target))), cancellationToken);

    /// <summary>Acquires a synthesis client for an in-memory profile.</summary>
    public Task<SpeechSynthesizer> CreateSpeechSynthesizerAsync(string alias, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.AcquireSpeechClient, _ => Task.FromResult(AcquireSynthesizer(GetMemoryTarget(alias))), cancellationToken);

    /// <summary>Acquires a synthesis client for an explicitly persisted profile.</summary>
    public Task<SpeechSynthesizer> CreateSpeechSynthesizerFromStoreAsync(string alias, CancellationToken cancellationToken = default) =>
        AcquireSpeechFromStoreAsync(alias, AcquireSynthesizer, cancellationToken);

    /// <summary>Reports documented speech route support without probing model, voice, or account access.</summary>
    public Task<CapabilityAssessment> GetSpeechCapabilityAsync(ChatTarget target, CancellationToken cancellationToken = default) =>
        RunAsync(OdAiOperation.CheckSpeechCapabilities, _ => Task.FromResult(
            ResolveProviderTarget(target).Provider == ChatProvider.ElevenLabs
                ? new CapabilityAssessment(CapabilityStatus.Supported, "ElevenLabs documents transcription and synthesis routes. Model and voice access are not probed.")
                : new CapabilityAssessment(CapabilityStatus.Unsupported, "The selected provider has no OD.AI speech adapter.")),
            cancellationToken);

    private Task<T> AcquireSpeechFromStoreAsync<T>(string alias, Func<ResolvedTarget, T> acquire, CancellationToken cancellationToken) =>
        RunAsync(OdAiOperation.AcquireSpeechClient, async token =>
        {
            ChatProfile profile = await LoadRequiredAsync(alias, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            return acquire(ResolveProviderTarget(profile.Target));
        }, cancellationToken);

    private SpeechTranscriber AcquireTranscriber(ResolvedTarget target) => new(target, _handlerFactory, _credentialResolver, _events);

    private SpeechSynthesizer AcquireSynthesizer(ResolvedTarget target) => new(target, _handlerFactory, _credentialResolver, _events);
}
