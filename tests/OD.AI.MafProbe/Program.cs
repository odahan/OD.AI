using System.Reflection;
using Microsoft.Agents.AI;
using OD.AI;
using OD.AI.Tests;
using OD.AI.Wpf.Tests;

string? library = typeof(OdAi).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
string? framework = typeof(ChatClientAgent).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
Console.WriteLine($"OD.AI profile qualification ({library}) using Microsoft Agent Framework ({framework})");

var profiles = new MafProfileTests();
var editor = new ProfileEditorTests();
(string Description, Func<Task> Run)[] checks =
[
    ("Concurrent MAF runs with independent profile revisions", profiles.Running_agent_keeps_its_stored_target_while_another_agent_uses_a_new_revision),
    ("Mismatched profile alias rejected", () => profiles.Inconsistent_store_results_do_not_silently_select_a_target("different-alias", 1)),
    ("Invalid profile revision rejected", () => profiles.Inconsistent_store_results_do_not_silently_select_a_target("requested", 0)),
    ("Unsupported, supported and unknown capabilities", profiles.Capabilities_distinguish_supported_unsupported_and_unknown_without_traffic),
    ("Caller cancellation without retry", () => profiles.Abandoning_a_maf_stream_releases_its_reader_without_retry(true)),
    ("Early stream exit without retry", () => profiles.Abandoning_a_maf_stream_releases_its_reader_without_retry(false)),
    ("WPF selection and safe error reporting", editor.Editor_selects_stored_targets_and_reports_errors_without_leaking_provider_payloads),
    ("WPF cancellation and manual model entry", editor.Discovery_can_be_cancelled_and_an_unsupported_catalogue_keeps_manual_entry)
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
