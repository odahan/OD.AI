using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace OD.AI;

/// <summary>Transcribes a complete WAV recording using the selected provider and model.</summary>
public sealed class SpeechTranscriber : IAsyncDisposable
{
    private readonly string _model;
    private readonly ProviderHttpClient _transport;

    internal SpeechTranscriber(ResolvedTarget target, Func<HttpMessageHandler> handlerFactory,
        OdAiCredentialResolver? resolver, EventPump? events)
    {
        _model = target.Model;
        _transport = ElevenLabsSpeech.CreateTransport(target, handlerFactory, resolver, events, "v1/speech-to-text", OdAiOperation.Transcribe);
    }

    /// <summary>Returns the transcript of a WAV stream read from its current position. The caller owns the stream.</summary>
    /// <param name="audio">A readable RIFF/WAVE stream, which may be non-seekable.</param>
    /// <param name="languageCode">An optional two- or three-letter ISO 639 code. Null requests language detection.</param>
    /// <param name="cancellationToken">Cancels the upload and transcript response.</param>
    public Task<SpeechTranscript> TranscribeAsync(Stream audio, string? languageCode = null, CancellationToken cancellationToken = default) =>
        _transport.RunAsync(async token =>
        {
            ArgumentNullException.ThrowIfNull(audio);
            if (!audio.CanRead)
                throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Supply a readable audio stream.");
            if (languageCode is not null && (languageCode.Length is not (2 or 3) || !languageCode.All(char.IsAsciiLetter)))
                throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Use a two- or three-letter language code.");

            using var form = new MultipartFormDataContent();
            form.Add(new StringContent(_model), "model_id");
            form.Add(new StringContent("none"), "timestamps_granularity");
            form.Add(new StringContent("false"), "tag_audio_events");
            if (languageCode is not null)
                form.Add(new StringContent(languageCode.ToLowerInvariant()), "language_code");
            form.Add(await WaveUpload.CreateAsync(audio, token).ConfigureAwait(false), "file", "recording.wav");
            return await _transport.SendAsync(form, ReadTranscriptAsync, ElevenLabsSpeech.ClassifyFailureAsync, token).ConfigureAwait(false);
        }, cancellationToken);

    /// <summary>Cancels outstanding transcriptions and releases the transport.</summary>
    public ValueTask DisposeAsync() => _transport.DisposeAsync();

    private static async Task<SpeechTranscript> ReadTranscriptAsync(HttpResponseMessage response, CancellationToken token)
    {
        using JsonDocument document = await ProviderHttpClient.ReadJsonAsync(response, token).ConfigureAwait(false);
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("text", out JsonElement text) ||
            text.ValueKind != JsonValueKind.String)
            throw new OdAiException(OdAiErrorKind.InvalidResponse, "The speech provider did not return a transcript.");

        string? language = null;
        if (root.TryGetProperty("language_code", out JsonElement code))
        {
            if (code.ValueKind is not (JsonValueKind.String or JsonValueKind.Null))
                throw new OdAiException(OdAiErrorKind.InvalidResponse, "The speech provider returned an invalid language code.");
            language = code.GetString();
        }
        return new SpeechTranscript(text.GetString()!, language);
    }

    /// <summary>Uploads the checked header followed by the original stream without taking ownership of it.</summary>
    private sealed class WaveUpload(Stream audio, byte[] header) : HttpContent
    {
        internal static async Task<WaveUpload> CreateAsync(Stream audio, CancellationToken token)
        {
            byte[] header = new byte[12];
            int read = await audio.ReadAtLeastAsync(header, header.Length, false, token).ConfigureAwait(false);
            if (read != header.Length || !header.AsSpan(0, 4).SequenceEqual("RIFF"u8) ||
                !header.AsSpan(8, 4).SequenceEqual("WAVE"u8))
                throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Supply an audio recording in RIFF/WAVE format.");

            var content = new WaveUpload(audio, header);
            content.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");
            return content;
        }

        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) =>
            SerializeToStreamAsync(stream, context, CancellationToken.None);

        protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context, CancellationToken cancellationToken)
        {
            await stream.WriteAsync(header, cancellationToken).ConfigureAwait(false);
            await audio.CopyToAsync(stream, cancellationToken).ConfigureAwait(false);
        }

        protected override bool TryComputeLength(out long length)
        {
            length = audio.CanSeek ? header.Length + audio.Length - audio.Position : 0;
            return audio.CanSeek;
        }
    }
}

/// <summary>A transcript with the language reported by the provider, when available.</summary>
/// <param name="Text">The complete transcript.</param>
/// <param name="LanguageCode">The provider-reported language code.</param>
public sealed record SpeechTranscript(string Text, string? LanguageCode);
