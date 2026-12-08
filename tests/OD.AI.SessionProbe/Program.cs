using System.Reflection;
using OD.AI;
using OD.AI.Tests;

string? version = typeof(OdAi).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
Console.WriteLine($"OD.AI chat session qualification ({version})");

var fixture = new ChatSessionTests();
(string Description, Func<Task> Run)[] checks =
[
    ("Concurrent Ollama calls and independent clients", fixture.Overlapping_calls_share_one_snapshot_but_other_clients_are_isolated),
    ("Terminal failure, cancellation and early disposal", fixture.Failure_cancellation_and_abandonment_have_distinct_outcomes),
    ("Partial and missing token counts", fixture.Missing_and_partial_usage_have_independent_coverage),
    ("OpenAI official streaming usage", () => fixture.Streaming_usage_is_counted_once_per_metric_and_only_official_requests_include_usage(true)),
    ("OpenAI-compatible streaming usage without new options", () => fixture.Streaming_usage_is_counted_once_per_metric_and_only_official_requests_include_usage(false)),
    ("ChatGPT account terminal usage and catalogue reuse", () => new ChatGptAccountTests()
        .Catalogue_and_both_chat_entry_points_use_only_the_selected_account_and_terminal_result(""))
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
