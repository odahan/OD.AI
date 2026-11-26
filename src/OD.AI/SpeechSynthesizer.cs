namespace OD.AI;

/// <summary>Synthesizes a complete MP3 using the selected provider, model, and voice.</summary>
public sealed class SpeechSynthesizer : IAsyncDisposable
{
    private const string Mp3MediaType = "audio/mpeg";
    private readonly string _model;
    private readonly ProviderHttpClient _transport;

    internal SpeechSynthesizer(ResolvedTarget target, Func<HttpMessageHandler> handlerFactory,
        OdAiCredentialResolver? resolver, EventPump? events)
    {
        _model = target.Model;
        _transport = ElevenLabsSpeech.CreateTransport(target, handlerFactory, resolver, events, "v1/text-to-speech/", OdAiOperation.SynthesizeSpeech);
    }

    /// <summary>Generates a buffered MP3. Its bytes remain available after the client is disposed.</summary>
    /// <param name="text">The text to read aloud.</param>
    /// <param name="voiceId">The configured provider voice identifier.</param>
    /// <param name="cancellationToken">Cancels synthesis and the audio response read.</param>
    public Task<SynthesizedSpeech> SynthesizeAsync(string text, string voiceId, CancellationToken cancellationToken = default) =>
        _transport.RunAsync(token =>
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Supply text to synthesize.");
            if (string.IsNullOrWhiteSpace(voiceId) || !voiceId.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_'))
                throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Supply a valid ElevenLabs voice identifier.");

            var payload = ProviderHttpClient.CreateJsonContent(new RequestBody(text, _model));
            return _transport.SendAsync(payload, ReadAudioAsync, ElevenLabsSpeech.ClassifyFailureAsync,
                token, voiceId + "?output_format=mp3_44100_128");
        }, cancellationToken);

    /// <summary>Cancels outstanding synthesis requests and releases the transport.</summary>
    public ValueTask DisposeAsync() => _transport.DisposeAsync();

    private static async Task<SynthesizedSpeech> ReadAudioAsync(HttpResponseMessage response, CancellationToken token)
    {
        if (!string.Equals(response.Content.Headers.ContentType?.MediaType, Mp3MediaType, StringComparison.OrdinalIgnoreCase))
            throw InvalidAudio();
        byte[] bytes = await response.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false);
        bool hasTag = bytes.Length >= 10 && bytes.AsSpan(0, 3).SequenceEqual("ID3"u8);
        bool hasFrame = bytes.Length >= 4 && bytes[0] == 0xff && (bytes[1] & 0xe0) == 0xe0;
        return hasTag || hasFrame ? new SynthesizedSpeech(bytes, Mp3MediaType) : throw InvalidAudio();
    }

    private static OdAiException InvalidAudio() => new(OdAiErrorKind.InvalidResponse, "The speech provider did not return MP3 audio.");

    private sealed record RequestBody(string Text, string ModelId);
}

/// <summary>Buffered speech audio and its media type.</summary>
/// <param name="Audio">The audio bytes, independent of the client lifetime.</param>
/// <param name="MediaType">The audio media type.</param>
public sealed record SynthesizedSpeech(ReadOnlyMemory<byte> Audio, string MediaType);
