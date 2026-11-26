using System.Reflection;
using OD.AI;
using OD.AI.Tests;

string? version = typeof(OdAi).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
Console.WriteLine($"OD.AI extended chat qualification ({version}, synthetic transport)");
Console.WriteLine("POST https://api.openai.com/v1/chat/completions | gpt-5.4-mini-2026-03-17 | fixture API key");

var fixture = new ExtendedChatTests();
(string Description, Func<Task> Run)[] checks =
[
    ("Strict JSON Schema request and local result validation", fixture.Structured_output_is_requested_and_validated_locally),
    ("Out-of-schema JSON", () => fixture.Invalid_structured_output_is_rejected("""{"city":false,"samples":[1],"note":null}""")),
    ("PNG and inline PDF", () => fixture.Multimodal_inputs_preserve_inline_image_and_pdf_bytes("png", "image/png")),
    ("JPEG and inline PDF", () => fixture.Multimodal_inputs_preserve_inline_image_and_pdf_bytes("jpeg", "image/jpeg")),
    ("Function call and host-provided result", fixture.Tool_call_is_returned_and_only_the_host_supplies_a_correlated_result),
    ("Undeclared function rejected", () => fixture.Rejects_malformed_or_undeclared_tool_calls("{}", "unlisted_tool")),
    ("Unsupported formats, options and model capability reporting", fixture.Unsupported_inputs_fail_before_transport_and_capabilities_are_model_scoped),
    ("Existing complete and streamed text chat", () => fixture.Existing_text_and_text_streaming_keep_the_same_request_contract("")),
    ("Complete and streamed text chat with empty tool calls", () => fixture.Existing_text_and_text_streaming_keep_the_same_request_contract(",\"tool_calls\":[]"))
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
