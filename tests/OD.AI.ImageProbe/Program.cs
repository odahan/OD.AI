using System.Reflection;
using OD.AI;
using OD.AI.Tests;

string? version = typeof(OdAi).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
Console.WriteLine($"OD.AI image generation qualification ({version}, synthetic transport)");
Console.WriteLine("POST https://api.openai.com/v1/images/generations | gpt-image-2.6-flare | fixture API key");

var fixture = new ImageGenerationTests();
(string Description, Func<Task> Run)[] checks =
[
    ("Default square PNG survives client disposal", () => fixture.Generates_buffered_image_with_requested_size_and_format(
        ImageGenerationSize.Square, ImageOutputFormat.Png, "1024x1024", "png")),
    ("Portrait JPEG", () => fixture.Generates_buffered_image_with_requested_size_and_format(
        ImageGenerationSize.Portrait, ImageOutputFormat.Jpeg, "1024x1536", "jpeg")),
    ("Landscape WebP", () => fixture.Generates_buffered_image_with_requested_size_and_format(
        ImageGenerationSize.Landscape, ImageOutputFormat.WebP, "1536x1024", "webp")),
    ("Memory and persisted profiles keep separate credentials", fixture.Memory_and_persisted_aliases_resolve_separate_credentials),
    ("Invalid options and unqualified targets", fixture.Rejects_unqualified_targets_and_invalid_input_without_sending_requests),
    ("Malformed base64", () => fixture.Rejects_invalid_response_without_retry("""{"data":[{"b64_json":"?invalid"}]}""")),
    ("Inconsistent encoding or metadata", fixture.Rejects_wrong_encoding_or_inconsistent_metadata),
    ("Provider quota error", fixture.Classifies_provider_errors_without_exposing_response_content),
    ("Cancellation during response read", () => fixture.Cancellation_interrupts_response_read_and_reports_diagnostics(disposeClient: false)),
    ("Disposing the client cancels the response read", () => fixture.Cancellation_interrupts_response_read_and_reports_diagnostics(disposeClient: true))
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
