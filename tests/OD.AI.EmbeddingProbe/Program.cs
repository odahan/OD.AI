using System.Reflection;
using OD.AI;
using OD.AI.Tests;

string? version = typeof(OdAi).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
Console.WriteLine($"OD.AI embedding qualification ({version})");

var fixture = new EmbeddingTests();
(string Description, Func<Task> Run)[] checks =
[
    ("Independent Ollama and OpenAI targets with different dimensions", fixture.Distinct_generators_keep_their_routes_models_and_dimensions_in_parallel),
    ("Capability reporting and local input validation", fixture.Capabilities_and_empty_or_invalid_inputs_leave_the_transport_idle),
    ("Invalid batch rejection", () => fixture.Invalid_batches_fail_as_a_whole_without_leaking_response_data(false, """{"model":"local-embed","embeddings":[[]]}""")),
    ("Explicit compatible endpoint without fallback", fixture.Compatible_generation_preserves_the_explicit_base_and_never_falls_back),
    ("Embedding credential and destination isolation", fixture.Credential_and_destination_policies_also_apply_to_embeddings),
    ("Cancellation and content-free diagnostics", () => fixture.Cancellation_or_timeout_interrupts_response_read_and_diagnostics_contain_no_input(true))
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
