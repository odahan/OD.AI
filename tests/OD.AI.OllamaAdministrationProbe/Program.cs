using System.Reflection;
using OD.AI;
using OD.AI.Tests;

string? version = typeof(OdAi).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
if (args.Length > 0)
    return await LiveProbe.RunAsync(args, version);

Console.WriteLine($"OD.AI Ollama administration qualification ({version}, synthetic Ollama 0.40.18)");
var fixture = new OllamaAdministrationTests();
(string Description, Func<Task> Run)[] checks =
[
    ("Installed/resident inventories, timestamps and model metadata", fixture.Inspection_reports_installed_resident_and_optional_metadata_separately),
    ("Unknown inventory and unsupported route", fixture.Unavailable_inventory_is_unknown_and_blocks_changes),
    ("Read-only acquisition and host protection", fixture.Protected_models_and_read_only_clients_cannot_mutate_the_engine),
    ("Two chat clients and profile change without administration traffic", fixture.Profile_switch_and_chat_disposal_do_not_change_residence),
    ("Explicit context and retention, observed load and unload", fixture.Load_and_unload_map_explicit_options_and_observe_the_effect),
    ("Digest mismatch and upstream model rejection", fixture.Mismatched_and_remote_models_are_rejected_before_residency_changes),
    ("Per-layer pull progress and manifest observation", fixture.Pull_reports_layer_progress_then_attests_the_selected_tag),
    ("Cancellation, contention and separate inspection", fixture.Cancelling_pull_stops_local_wait_and_allows_an_independent_inspection),
    ("Unacknowledged pull", () => fixture.Failed_or_unacknowledged_pull_is_not_retried(
        """{"status":"pulling"}""", OdAiErrorKind.IncompleteResponse)),
    ("Malformed pull response", () => fixture.Failed_or_unacknowledged_pull_is_not_retried("{", OdAiErrorKind.InvalidResponse)),
    ("Unload acknowledgement is distinct from observed residence", fixture.Acknowledgement_is_distinct_from_the_observed_runner_state),
    ("Engine overload", () => fixture.Engine_refusals_and_overload_are_classified_without_retry(
        System.Net.HttpStatusCode.ServiceUnavailable, OdAiErrorKind.AdministrationBusy)),
    ("Engine refusal", () => fixture.Engine_refusals_and_overload_are_classified_without_retry(
        System.Net.HttpStatusCode.Forbidden, OdAiErrorKind.AccessDenied)),
    ("Invalid target and loading options", fixture.Invalid_destination_model_or_load_options_never_send_requests)
];

foreach (var (description, run) in checks)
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
