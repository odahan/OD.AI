using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using Xunit;

namespace OD.AI.Tests;

/// <summary>Exercises both ElevenLabs speech routes with synthetic transports and audio.</summary>
public sealed class SpeechTests
{
    private const string Voice = "fixtureVoice";
    private const string Text = "A synthetic speech test.";
    private const string Transcript = """{"text":"Synthetic transcript","language_code":"fra"}""";
    private static readonly byte[] Wave = ReadFixture("recording.wav");
    private static readonly byte[] Mp3 = ReadFixture("synthesis.mp3");
    private static readonly ChatTarget TranscriptionTarget = new(ChatProvider.ElevenLabs, "scribe_v3")
    {
        Authentication = ChatAuthentication.ApiKey,
        CredentialReference = "test-elevenlabs-key"
    };
    private static readonly ChatTarget SynthesisTarget = TranscriptionTarget with { Model = "eleven_multilingual_v2" };

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Wav_transcription_sends_original_bytes_and_keeps_the_input_open(bool explicitLanguage)
    {
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Json(Transcript)) };
        int keyResolutions = 0;
        await using var context = await server.OpenAsync(new()
        {
            CredentialResolver = (reference, _) =>
            {
                Interlocked.Increment(ref keyResolutions);
                return TestKey(reference);
            }
        });

        Assert.Equal(CapabilityStatus.Supported, (await context.GetSpeechCapabilityAsync(TranscriptionTarget)).Status);
        using var input = new NonSeekableMemoryStream(Wave);
        await using (var client = await context.CreateSpeechTranscriberAsync(TranscriptionTarget))
        {
            Assert.Empty(server.Requests);
            Assert.Equal(0, keyResolutions);
            var result = await client.TranscribeAsync(input, explicitLanguage ? "FR" : null);
            Assert.Equal(new SpeechTranscript("Synthetic transcript", "fra"), result);
        }

        Assert.True(input.CanRead);
        Assert.Equal(-1, input.ReadByte());
        Assert.Equal(1, keyResolutions);
        var request = Assert.Single(server.Requests);
        Assert.Equal("https://api.elevenlabs.io/v1/speech-to-text", request.Uri.AbsoluteUri);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("test-elevenlabs-key", request.ApiKey);
        Assert.Null(request.Authorization);
        Assert.Equal("multipart/form-data", request.ContentType);
        Assert.Contains("audio/wav", request.Body!, StringComparison.Ordinal);
        Assert.Contains("recording.wav", request.Body!, StringComparison.Ordinal);
        Assert.Contains("scribe_v3", request.Body!, StringComparison.Ordinal);
        if (explicitLanguage)
        {
            Assert.Contains("language_code", request.Body!, StringComparison.Ordinal);
            Assert.Contains("\r\nfr\r\n", request.Body!, StringComparison.Ordinal);
        }
        else
        {
            Assert.DoesNotContain("language_code", request.Body!, StringComparison.Ordinal);
        }

        Assert.True(request.BinaryBody!.AsSpan().IndexOf(Wave) >= 0);
    }

    [Fact]
    public async Task Mp3_synthesis_uses_the_explicit_voice_and_returns_bytes_after_disposal()
    {
        var server = new TestServer { Reply = (_, _) => Task.FromResult(AudioResponse(new ByteArrayContent(Mp3))) };
        await using var context = await server.OpenAsync(new() { CredentialResolver = (reference, _) => TestKey(reference) });
        SynthesizedSpeech speech;
        await using (var client = await context.CreateSpeechSynthesizerAsync(SynthesisTarget))
        {
            Assert.Empty(server.Requests);
            speech = await client.SynthesizeAsync(Text, Voice);
        }
        Assert.Equal("audio/mpeg", speech.MediaType);
        Assert.Equal(Mp3, speech.Audio.ToArray());
        Assert.Single(server.Disposals);
        var request = Assert.Single(server.Requests);
        Assert.Equal("https://api.elevenlabs.io/v1/text-to-speech/fixtureVoice?output_format=mp3_44100_128", request.Uri.AbsoluteUri);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("test-elevenlabs-key", request.ApiKey);
        Assert.Null(request.Authorization);
        Assert.Equal("application/json", request.ContentType);
        Assert.Equal(Text, request.Json().GetProperty("text").GetString());
        Assert.Equal("eleven_multilingual_v2", request.Json().GetProperty("model_id").GetString());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task Audio_without_content_length_is_bounded_at_the_configured_size(int bytesOverLimit)
    {
        var server = new TestServer
        {
            Reply = (_, _) => Task.FromResult(AudioResponse(new StreamContent(new NonSeekableMemoryStream(Mp3))))
        };
        await using var context = await server.OpenAsync(new OdAiOptions
        {
            CredentialResolver = (reference, _) => TestKey(reference),
            MaxResponseBytes = Mp3.Length - bytesOverLimit
        });
        await using var client = await context.CreateSpeechSynthesizerAsync(SynthesisTarget);

        if (bytesOverLimit == 0)
        {
            Assert.Equal(Mp3, (await client.SynthesizeAsync(Text, Voice)).Audio.ToArray());
        }
        else
        {
            var error = await Assert.ThrowsAsync<OdAiException>(() => client.SynthesizeAsync(Text, Voice));
            Assert.Equal(OdAiErrorKind.InvalidResponse, error.Kind);
            Assert.Contains("size limit", error.Message);
        }
    }

    [Fact]
    public async Task Memory_and_persistent_profiles_keep_model_and_key_isolated()
    {
        string folder = Directory.CreateTempSubdirectory("odai-speech-").FullName;
        var server = new TestServer
        {
            Reply = (request, _) => Task.FromResult(request.ContentType == "multipart/form-data"
                ? TestServer.Json(Transcript)
                : AudioResponse(new ByteArrayContent(Mp3)))
        };
        var options = new OdAiOptions
        {
            CredentialResolver = (reference, _) => TestKey(reference),
            ProfileStore = new JsonChatProfileStore(Path.Combine(folder, "profiles.json"))
        };
        try
        {
            await using (var writer = await server.OpenAsync(options))
                await writer.SaveProfileAsync("audio", SynthesisTarget with { CredentialReference = "persisted-key" });

            await using var context = await server.OpenAsync(options);
            await context.SetMemoryProfileAsync("audio", TranscriptionTarget with { CredentialReference = "memory-key" });
            await using var synthesis = await context.CreateSpeechSynthesizerFromStoreAsync("audio");
            await using var transcription = await context.CreateSpeechTranscriberAsync("audio");
            Assert.Empty(server.Requests);

            using var recording = new MemoryStream(Wave, writable: false);
            _ = await transcription.TranscribeAsync(recording);
            _ = await synthesis.SynthesizeAsync(Text, Voice);
            TestServer.ObservedRequest[] requests = server.Requests.ToArray();
            Assert.Contains("scribe_v3", requests[0].Body!, StringComparison.Ordinal);
            Assert.Equal("memory-key", requests[0].ApiKey);
            Assert.Equal("eleven_multilingual_v2", requests[1].Json().GetProperty("model_id").GetString());
            Assert.Equal("persisted-key", requests[1].ApiKey);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public async Task Invalid_audio_language_voice_or_endpoint_does_not_send_a_request()
    {
        var server = new TestServer();
        await using var context = await server.OpenAsync(new() { CredentialResolver = (_, _) => throw new InvalidOperationException() });
        var other = new ChatTarget(ChatProvider.Ollama, "unrelated");
        Assert.Equal(CapabilityStatus.Unsupported, (await context.GetSpeechCapabilityAsync(other)).Status);
        Assert.Equal(OdAiErrorKind.CapabilityUnsupported,
            (await Assert.ThrowsAsync<OdAiException>(() => context.CreateSpeechTranscriberAsync(other))).Kind);
        Assert.Equal(OdAiErrorKind.CapabilityUnsupported,
            (await Assert.ThrowsAsync<OdAiException>(() => context.CreateChatClientAsync(TranscriptionTarget))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => context.CreateSpeechSynthesizerAsync(
                SynthesisTarget with { Endpoint = new Uri("https://example.test/") }))).Kind);

        await using var transcriber = await context.CreateSpeechTranscriberAsync(TranscriptionTarget);
        await using var synthesizer = await context.CreateSpeechSynthesizerAsync(SynthesisTarget);
        using var invalid = new MemoryStream(Mp3, writable: false);
        using var empty = new MemoryStream();
        using var valid = new MemoryStream(Wave, writable: false);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => transcriber.TranscribeAsync(null!))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => transcriber.TranscribeAsync(invalid))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => transcriber.TranscribeAsync(empty))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => transcriber.TranscribeAsync(valid, "fr-FR"))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidConfiguration,
            (await Assert.ThrowsAsync<OdAiException>(() => synthesizer.SynthesizeAsync(Text, "../models"))).Kind);
        Assert.True(invalid.CanRead);
        Assert.Equal(0, valid.Position);
        Assert.Empty(server.Requests);
    }

    [Theory]
    [InlineData("""{"detail":{"code":"voice_not_found","message":"private provider details"}}""", OdAiErrorKind.VoiceNotFound)]
    [InlineData("""{"detail":{"status":"voice_not_found","message":"private provider details"}}""", OdAiErrorKind.VoiceNotFound)]
    [InlineData("private provider details", OdAiErrorKind.ProviderFailure)]
    public async Task Voice_errors_are_classified_without_including_the_response_or_retrying(string errorBody, OdAiErrorKind kind)
    {
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Json(errorBody, HttpStatusCode.NotFound)) };
        await using var context = await server.OpenAsync(new() { CredentialResolver = (reference, _) => TestKey(reference) });
        await using var client = await context.CreateSpeechSynthesizerAsync(SynthesisTarget);

        var error = await Assert.ThrowsAsync<OdAiException>(() => client.SynthesizeAsync(Text, Voice));
        Assert.Equal(kind, error.Kind);
        Assert.Equal(HttpStatusCode.NotFound, error.StatusCode);
        Assert.DoesNotContain("private provider details", error.Message, StringComparison.Ordinal);
        Assert.Single(server.Requests);
    }

    [Fact]
    public async Task Invalid_transcript_and_non_mp3_responses_are_rejected()
    {
        var server = new TestServer { Reply = (_, _) => Task.FromResult(TestServer.Json("""{"text":null}""")) };
        await using var context = await server.OpenAsync(new() { CredentialResolver = (reference, _) => TestKey(reference) });
        await using var transcriber = await context.CreateSpeechTranscriberAsync(TranscriptionTarget);
        await using var synthesizer = await context.CreateSpeechSynthesizerAsync(SynthesisTarget);
        using var recording = new MemoryStream(Wave, writable: false);
        Assert.Equal(OdAiErrorKind.InvalidResponse,
            (await Assert.ThrowsAsync<OdAiException>(() => transcriber.TranscribeAsync(recording))).Kind);
        Assert.Equal(OdAiErrorKind.InvalidResponse,
            (await Assert.ThrowsAsync<OdAiException>(() => synthesizer.SynthesizeAsync(Text, Voice))).Kind);

        server.Reply = (_, _) => Task.FromResult(AudioResponse(new ByteArrayContent(Wave)));
        Assert.Equal(OdAiErrorKind.InvalidResponse,
            (await Assert.ThrowsAsync<OdAiException>(() => synthesizer.SynthesizeAsync(Text, Voice))).Kind);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Cancellation_reaches_response_reads_and_diagnostics(bool transcription)
    {
        var events = new ConcurrentQueue<OdAiEvent>();
        using var response = new PausedStream(transcription ? "{" : "ID3", "");
        var server = new TestServer
        {
            Reply = (_, _) => Task.FromResult(transcription ? TestServer.Stream(response) : AudioResponse(new StreamContent(response)))
        };
        await using (var context = await server.OpenAsync(new()
        {
            CredentialResolver = (reference, _) => TestKey(reference),
            EventSink = (value, _) =>
            {
                events.Enqueue(value);
                return ValueTask.CompletedTask;
            }
        }))
        {
            await using var transcriber = await context.CreateSpeechTranscriberAsync(TranscriptionTarget);
            await using var synthesizer = await context.CreateSpeechSynthesizerAsync(SynthesisTarget);
            using var recording = new MemoryStream(Wave, writable: false);
            using var cancellation = new CancellationTokenSource();
            Task result = transcription
                ? transcriber.TranscribeAsync(recording, cancellationToken: cancellation.Token)
                : synthesizer.SynthesizeAsync(Text, Voice, cancellation.Token);
            await response.Reading.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await cancellation.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => result);
            Assert.True(response.CancellationObserved.Task.IsCompletedSuccessfully);
            Assert.True(recording.CanRead);
        }
        OdAiOperation operation = transcription ? OdAiOperation.Transcribe : OdAiOperation.SynthesizeSpeech;
        OdAiEvent[] attempt = events.Where(value => value.Operation == operation).ToArray();
        Assert.Equal(new[] { OdAiStage.Started, OdAiStage.Cancelled }, attempt.Select(value => value.Stage));
        Assert.Equal(attempt[0].OperationId, attempt[1].OperationId);
        Assert.Equal(OdAiErrorKind.Cancelled, attempt[1].Error);
    }

    private static HttpResponseMessage AudioResponse(HttpContent content)
    {
        content.Headers.ContentType = new MediaTypeHeaderValue("audio/mpeg");
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
    }

    private static ValueTask<OdAiCredential?> TestKey(string reference) =>
        ValueTask.FromResult<OdAiCredential?>(new(OdAiCredentialKind.ApiKey, reference));

    private static byte[] ReadFixture(string filename)
    {
        using Stream input = typeof(SpeechTests).Assembly.GetManifestResourceStream($"OD.AI.Tests.SpeechFixtures.{filename}")!;
        using var output = new MemoryStream();
        input.CopyTo(output);
        return output.ToArray();
    }

    /// <summary>Simulates an audio source that cannot be rewound.</summary>
    private sealed class NonSeekableMemoryStream(byte[] data) : MemoryStream(data, writable: false)
    {
        public override bool CanSeek => false;
    }
}
