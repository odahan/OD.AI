using System.Reflection;
using OD.AI;
using OD.AI.Tests;

string? version = typeof(OdAi).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
Console.WriteLine($"OD.AI Claude qualification ({version}, synthetic transport)");
Console.WriteLine("https://api.anthropic.com | anthropic-version: 2026-10-21 | fixture API key");

var fixture = new ClaudeTests();
(string Description, Func<Task> Run)[] checks =
[
    ("Paginated model catalogue", fixture.Catalogue_follows_cursors_with_the_same_native_endpoint_and_key),
    ("Complete chat with direct and persisted targets", fixture.Direct_and_persisted_targets_keep_model_and_key_isolated),
    ("Missing credential and invalid destination", fixture.Missing_key_and_custom_endpoint_fail_before_network),
    ("Streamed chat and cumulative token usage", () => fixture.Streams_text_and_requires_message_stop(true)),
    ("Truncated SSE after visible text", () => fixture.Streams_text_and_requires_message_stop(false)),
    ("Caller cancellation", () => fixture.Response_reads_observe_cancellation_and_deadline(true)),
    ("Request deadline", () => fixture.Response_reads_observe_cancellation_and_deadline(false)),
    ("Provider refusal and in-band error", fixture.Refusal_and_in_band_errors_do_not_expose_provider_details),
    ("Sonnet 5.5: PNG, PDF and validated structured response", () => fixture.Qualified_models_accept_image_pdf_and_validate_structured_output(
        "claude-sonnet-5-5", "png", "image/png")),
    ("Haiku 5.5: JPEG, PDF and validated structured response", () => fixture.Qualified_models_accept_image_pdf_and_validate_structured_output(
        "claude-haiku-5-5", "jpeg", "image/jpeg")),
    ("Sonnet 5.5: host-controlled function call and result", () => fixture.Tools_use_native_blocks_and_the_host_controls_execution("claude-sonnet-5-5")),
    ("Haiku 5.5: host-controlled function call and result", () => fixture.Tools_use_native_blocks_and_the_host_controls_execution("claude-haiku-5-5")),
    ("Target capabilities and invalid options", fixture.Reports_capabilities_and_rejects_incompatible_formats_models_and_options)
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
