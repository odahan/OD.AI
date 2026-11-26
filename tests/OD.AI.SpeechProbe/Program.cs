using System.Reflection;
using OD.AI;
using OD.AI.Tests;

string? version = typeof(OdAi).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
Console.WriteLine($"OD.AI speech qualification ({version}, synthetic transport)");

var fixture = new SpeechTests();
(string Description, Func<Task> Run)[] checks =
[
    ("ElevenLabs https://api.elevenlabs.io/v1/speech-to-text, scribe_v3, API key: WAV with a language hint",
        () => fixture.Wav_transcription_sends_original_bytes_and_keeps_the_input_open(explicitLanguage: true)),
    ("WAV with automatic language detection", () => fixture.Wav_transcription_sends_original_bytes_and_keeps_the_input_open(explicitLanguage: false)),
    ("ElevenLabs https://api.elevenlabs.io/v1/text-to-speech/{voice_id}, eleven_multilingual_v2, API key: buffered MP3 with explicit voice",
        fixture.Mp3_synthesis_uses_the_explicit_voice_and_returns_bytes_after_disposal),
    ("Memory and persistent profile isolation", fixture.Memory_and_persistent_profiles_keep_model_and_key_isolated),
    ("Invalid formats, language, voice and destination", fixture.Invalid_audio_language_voice_or_endpoint_does_not_send_a_request),
    ("Unavailable voice", () => fixture.Voice_errors_are_classified_without_including_the_response_or_retrying(
        """{"detail":{"code":"voice_not_found","message":"private provider details"}}""", OdAiErrorKind.VoiceNotFound)),
    ("Invalid transcription and synthesis responses", fixture.Invalid_transcript_and_non_mp3_responses_are_rejected),
    ("Transcription cancellation", () => fixture.Cancellation_reaches_response_reads_and_diagnostics(transcription: true)),
    ("Synthesis cancellation", () => fixture.Cancellation_reaches_response_reads_and_diagnostics(transcription: false))
];

foreach ((string description, Func<Task> run) in checks)
{
    try
    {
        await run();
        Console.WriteLine($"PASS {description}");
    }
    catch (Exception failure)
    {
        Console.Error.WriteLine($"FAIL {description} ({failure.GetType().Name})");
        return 1;
    }
}

return 0;
