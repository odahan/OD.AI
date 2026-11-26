using System.Reflection;
using OD.AI;
using OD.AI.Tests;

string? version = typeof(OdAi).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
Console.WriteLine($"OD.AI account qualification ({version})");

var fixture = new ChatGptAccountTests();
(string Description, Func<Task> Run)[] checks =
[
    ("Account route disabled by default", () => fixture.Disabled_provider_refuses_before_browser_network_and_account_vault(false, false)),
    ("Closed host cannot enable the account route", () => fixture.Disabled_provider_refuses_before_browser_network_and_account_vault(false, true)),
    ("Eligible host must register the account route", () => fixture.Disabled_provider_refuses_before_browser_network_and_account_vault(true, false)),
    ("Synthetic sign-in, renewal, catalogue, inference and sign-out", fixture.Authorized_registration_runs_through_refresh_inference_and_sign_out),
    ("Refresh coordination across separate vault instances", fixture.Concurrent_refresh_reuses_the_rotated_credential_across_vault_instances),
    ("A partial stream fails without retry", () => fixture.Partial_refused_and_failed_responses_do_not_succeed_or_retry("[DONE]", OdAiErrorKind.IncompleteResponse))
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
