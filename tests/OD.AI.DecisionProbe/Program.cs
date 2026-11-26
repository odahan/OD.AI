using System.Net;
using System.Reflection;
using OD.AI;
using OD.AI.Tests;

string? version = typeof(OdAi).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
Console.WriteLine($"OD.AI System One qualification ({version}, synthetic transport)");

var fixture = new DecisionTests();
(string Description, Func<Task> Run)[] checks =
[
    ("TypeSafe https://api.typesafe.ai/v1/systemone, jev-latest, API key: choice, binary and score",
        () => fixture.Both_providers_return_three_typed_results(useTypeSafe: true)),
    ("Ollama http://127.0.0.1:11434/v1/systemone, nimble, anonymous: choice, binary and score",
        () => fixture.Both_providers_return_three_typed_results(useTypeSafe: false)),
    ("Memory and persistent profile isolation", fixture.Memory_and_persisted_profiles_keep_their_destinations_and_credential_references),
    ("Unsupported providers and invalid input", fixture.Invalid_targets_and_inputs_do_not_send_requests),
    ("Unknown choice option and malformed answers", fixture.Unknown_option_and_incompatible_answer_shapes_are_rejected),
    ("TypeSafe access denied without fallback", fixture.Provider_rejection_does_not_fall_back_to_another_provider),
    ("Unavailable Ollama endpoint", () => fixture.Http_failures_are_classified_without_exposing_provider_content(
        "404 page not found", HttpStatusCode.NotFound, OdAiErrorKind.CapabilityUnsupported)),
    ("Cancellation, timeout and disposal during response reads", fixture.Cancellation_timeout_and_disposal_interrupt_response_reads_and_report_distinct_outcomes)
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
