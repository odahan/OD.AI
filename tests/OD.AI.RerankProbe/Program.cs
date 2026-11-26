using System.Net;
using System.Reflection;
using OD.AI;
using OD.AI.Tests;

string? version = typeof(OdAi).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
Console.WriteLine($"OD.AI reranking qualification ({version}, synthetic transport)");

var fixture = new RerankTests();
(string Description, Func<Task> Run)[] checks =
[
    ("Cohere https://api.cohere.com/v2/rerank, rerank-v5.0-fast, API key: order, scores, original IDs and result limits",
        fixture.Provider_order_scores_and_original_ids_survive_the_wire_mapping),
    ("Memory and persistent profile isolation", fixture.Explicit_memory_and_persistent_targets_use_their_own_models_and_keys),
    ("Empty and invalid inputs", fixture.Empty_and_invalid_inputs_do_not_leave_the_client),
    ("Provider, destination and credential validation", fixture.Provider_and_credential_configuration_prevent_misdirected_requests),
    ("Invalid document index", () => fixture.Bad_provider_results_are_rejected(
        """{"results":[{"index":3,"relevance_score":0.9}]}""", 2)),
    ("Provider refusal without fallback", () => fixture.Provider_errors_are_classified_without_retries_or_response_details(
        HttpStatusCode.Forbidden, OdAiErrorKind.AccessDenied)),
    ("Cancellation propagates to response reads and diagnostics",
        fixture.Cancellation_during_response_read_reaches_the_transport_and_diagnostics)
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
