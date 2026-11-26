using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Xunit;

namespace OD.AI.Tests;

/// <summary>Qualifies structured, multimodal, and host-controlled tool exchanges on the OpenAI route.</summary>
public sealed class ExtendedChatTests
{
    private const string Model = "gpt-5.4-mini-2026-03-17";
    private const string ToolName = "lookup_weather";
    private const string Schema = """
        {
          "type":"object",
          "properties":{
            "city":{"type":"string"},
            "samples":{"type":"array","items":{"type":"integer"}},
            "note":{"anyOf":[{"type":"null"},{"type":"string","enum":["clear","rain"]}]}
          },
          "required":["city","samples","note"],
          "additionalProperties":false
        }
        """;
    private const string CallResponse = """
        {"choices":[{"message":{"content":null,"tool_calls":[{"id":"call_1","type":"function",
        "function":{"name":"lookup_weather","arguments":"{\"city\":\"Lyon\"}"}}]},"finish_reason":"tool_calls"}]}
        """;
    private static readonly ChatTarget Target = OpenAiProviderTests.Official with { Model = Model };

    [Fact]
    public async Task Structured_output_is_requested_and_validated_locally()
    {
        const string content = """{"city":"Lyon","samples":[0e-9,1.2e1,1200e-2,9.00],"note":"clear"}""";
        var server = Server(Completion(content));
        await using var context = await OpenAsync(server);
        using IChatClient client = await context.CreateChatClientAsync(Target);
        ChatResponse result = await client.GetResponseAsync(TestServer.Messages, StructuredOptions());
        Assert.Equal(content, result.Text);
        var request = Assert.Single(server.Requests);
        Assert.Equal("https://api.openai.com/v1/chat/completions", request.Uri.AbsoluteUri);
        Assert.Equal("Bearer extended-chat-fixture", request.Authorization);
        Assert.Equal(Model, request.Json().GetProperty("model").GetString());
        JsonElement format = request.Json().GetProperty("response_format");
        Assert.Equal("json_schema", format.GetProperty("type").GetString());
        JsonElement schema = format.GetProperty("json_schema");
        Assert.Equal("weather", schema.GetProperty("name").GetString());
        Assert.True(schema.GetProperty("strict").GetBoolean());
        Assert.True(JsonElement.DeepEquals(ReadJson(Schema), schema.GetProperty("schema")));
    }

    [Theory]
    [InlineData("""{"city":false,"samples":[1],"note":null}""")]
    [InlineData("""{"city":"Lyon","samples":[1.1],"note":null}""")]
    [InlineData("""{"city":"Lyon","samples":[12e-1],"note":null}""")]
    [InlineData("""{"city":"Lyon","samples":[1],"note":"snow"}""")]
    [InlineData("""{"city":"Lyon","samples":[1],"extra":true,"note":"clear"}""")]
    [InlineData("""{"city":"Lyon","samples":[1]}""")]
    [InlineData("""{"city":"Lyon","city":"Paris","samples":[1],"note":null}""")]
    [InlineData("{")]
    public async Task Invalid_structured_output_is_rejected(string content)
    {
        var server = Server(Completion(content));
        await using var context = await OpenAsync(server);
        using IChatClient client = await context.CreateChatClientAsync(Target);
        var error = await Assert.ThrowsAsync<OdAiException>(() => client.GetResponseAsync(TestServer.Messages, StructuredOptions()));
        Assert.Equal(OdAiErrorKind.InvalidResponse, error.Kind);
        Assert.Single(server.Requests);
    }

    [Theory]
    [InlineData("""{"choices":[{"message":{"content":null,"refusal":"fixture refusal"},"finish_reason":"stop"}]}""")]
    [InlineData("""{"choices":[{"message":{"content":"{"city":"Lyon","samples":[],"note":null}"},"finish_reason":"length"}]}""")]
    public async Task Refusals_and_truncated_results_do_not_return_validated_json(string body)
    {
        var server = Server(body);
        await using var context = await OpenAsync(server);
        using IChatClient client = await context.CreateChatClientAsync(Target);
        var error = await Assert.ThrowsAsync<OdAiException>(() => client.GetResponseAsync(TestServer.Messages, StructuredOptions()));
        Assert.Equal(OdAiErrorKind.InvalidResponse, error.Kind);
        Assert.DoesNotContain("fixture refusal", error.Message);
    }

    [Theory]
    [InlineData("png", "image/png")]
    [InlineData("jpeg", "image/jpeg")]
    public async Task Multimodal_inputs_preserve_inline_image_and_pdf_bytes(string extension, string mediaType)
    {
        using Stream fixture = typeof(ExtendedChatTests).Assembly.GetManifestResourceStream($"OD.AI.Tests.ImageFixtures.image.{extension}")!;
        using var buffer = new MemoryStream();
        fixture.CopyTo(buffer);
        byte[] image = buffer.ToArray();
        byte[] pdf = CreatePdf();
        var server = Server(Completion("A blue image and a one-page document."));
        await using var context = await OpenAsync(server);
        using IChatClient client = await context.CreateChatClientAsync(Target);
        ChatMessage[] messages = [new(ChatRole.User,
            [new TextContent("Describe both attachments."), new DataContent(image, mediaType),
             new DataContent(pdf, "application/pdf") { Name = "fixture.pdf" }])];
        Assert.Equal("A blue image and a one-page document.", (await client.GetResponseAsync(messages)).Text);
        JsonElement parts = Assert.Single(server.Requests).Json().GetProperty("messages")[0].GetProperty("content");
        Assert.Equal("Describe both attachments.", parts[0].GetProperty("text").GetString());
        Assert.Equal("image_url", parts[1].GetProperty("type").GetString());
        Assert.Equal($"data:{mediaType};base64,{Convert.ToBase64String(image)}", parts[1].GetProperty("image_url").GetProperty("url").GetString());
        Assert.Equal("file", parts[2].GetProperty("type").GetString());
        JsonElement file = parts[2].GetProperty("file");
        Assert.Equal("fixture.pdf", file.GetProperty("filename").GetString());
        Assert.Equal($"data:application/pdf;base64,{Convert.ToBase64String(pdf)}", file.GetProperty("file_data").GetString());
    }

    [Fact]
    public async Task Tool_call_is_returned_and_only_the_host_supplies_a_correlated_result()
    {
        const string finalText = "The fixture weather is clear.";
        int invocations = 0;
        var function = AIFunctionFactory.Create((string city) => { invocations++; return "clear"; }, ToolName, "Read fixture weather");
        var options = new ChatOptions { Tools = [function], ToolMode = ChatToolMode.RequireSpecific(ToolName), AllowMultipleToolCalls = false };
        var server = OpenAiProviderTests.Server();
        server.Reply = (request, _) => Task.FromResult(TestServer.Json(
            request.Json().GetProperty("messages").GetArrayLength() == 1 ? CallResponse : Completion(finalText)));
        await using var context = await OpenAsync(server);
        using IChatClient client = await context.CreateChatClientAsync(Target);
        ChatResponse result = await client.GetResponseAsync(TestServer.Messages, options);
        FunctionCallContent call = Assert.Single(Assert.Single(result.Messages).Contents.OfType<FunctionCallContent>());
        Assert.Equal(ChatFinishReason.ToolCalls, result.FinishReason);
        Assert.Equal("call_1", call.CallId);
        Assert.Equal(ToolName, call.Name);
        Assert.Equal("Lyon", Assert.IsType<JsonElement>(call.Arguments!["city"]).GetString());
        Assert.Equal(0, invocations);

        ChatMessage[] next = [.. TestServer.Messages, .. result.Messages,
            new(ChatRole.Tool, [new FunctionResultContent(call.CallId, new { condition = "clear" })])];
        Assert.Equal(finalText, (await client.GetResponseAsync(next)).Text);
        Assert.Equal(0, invocations);
        TestServer.ObservedRequest[] requests = server.Requests.ToArray();
        Assert.Equal(2, requests.Length);
        JsonElement first = requests[0].Json();
        Assert.Equal(ToolName, first.GetProperty("tools")[0].GetProperty("function").GetProperty("name").GetString());
        Assert.Equal(ToolName, first.GetProperty("tool_choice").GetProperty("function").GetProperty("name").GetString());
        Assert.False(first.GetProperty("parallel_tool_calls").GetBoolean());
        JsonElement messages = requests[1].Json().GetProperty("messages");
        Assert.Equal(call.CallId, messages[1].GetProperty("tool_calls")[0].GetProperty("id").GetString());
        Assert.Equal(call.CallId, messages[2].GetProperty("tool_call_id").GetString());
        Assert.Equal("clear", ReadJson(messages[2].GetProperty("content").GetString()!).GetProperty("condition").GetString());
    }

    [Theory]
    [InlineData("""{"city":"Lyon","city":"Paris"}""", ToolName)]
    [InlineData("[]", ToolName)]
    [InlineData("{}", "unlisted_tool")]
    public async Task Rejects_malformed_or_undeclared_tool_calls(string arguments, string name)
    {
        string body = JsonSerializer.Serialize(new
        {
            choices = new[] { new { finish_reason = "tool_calls", message = new
            {
                tool_calls = new[] { new { id = "call_1", type = "function", function = new { name, arguments } } }
            } } }
        });
        var server = Server(body);
        await using var context = await OpenAsync(server);
        using IChatClient client = await context.CreateChatClientAsync(Target);
        var tool = AIFunctionFactory.CreateDeclaration(ToolName, "Read fixture weather", ReadJson("""{"type":"object"}"""));
        var error = await Assert.ThrowsAsync<OdAiException>(() => client.GetResponseAsync(TestServer.Messages, new() { Tools = [tool] }));
        Assert.Equal(OdAiErrorKind.InvalidResponse, error.Kind);
    }

    [Fact]
    public async Task Unsupported_inputs_fail_before_transport_and_capabilities_are_model_scoped()
    {
        var server = Server(Completion("Unused"));
        await using var context = await OpenAsync(server);
        ChatCapabilities advanced = await context.GetChatCapabilitiesAsync(Target);
        ChatCapabilities ordinary = await context.GetChatCapabilitiesAsync(OpenAiProviderTests.Official);
        Assert.All(new[] { advanced.StructuredOutput, advanced.ImageInput, advanced.DocumentInput, advanced.ToolCalling },
            value => Assert.Equal(CapabilityStatus.Supported, value.Status));
        Assert.All(new[] { ordinary.StructuredOutput, ordinary.ImageInput, ordinary.DocumentInput, ordinary.ToolCalling },
            value => Assert.Equal(CapabilityStatus.Unsupported, value.Status));
        using IChatClient client = await context.CreateChatClientAsync(Target);
        using IChatClient plain = await context.CreateChatClientAsync(OpenAiProviderTests.Official);
        ChatMessage[] attachment = [new(ChatRole.User, [new DataContent("GIF89a"u8.ToArray(), "image/gif")])];
        ChatMessage[] wrongHeader = [new(ChatRole.User, [new DataContent("%PDF-"u8.ToArray(), "image/png")])];
        ChatMessage[] document = [new(ChatRole.User, [new DataContent(CreatePdf(), "application/pdf")])];
        var unsupportedKeyword = StructuredOptions(Schema.Replace("\"type\":\"string\"}", "\"type\":\"string\",\"pattern\":\"^L\"}"));
        Func<Task>[] invalid =
        [
            () => client.GetResponseAsync(attachment),
            () => client.GetResponseAsync(wrongHeader),
            () => plain.GetResponseAsync(document),
            () => client.GetResponseAsync(TestServer.Messages, unsupportedKeyword),
            () => plain.GetResponseAsync(TestServer.Messages, StructuredOptions()),
            () => client.GetStreamingResponseAsync(TestServer.Messages, StructuredOptions()).ToChatResponseAsync()
        ];
        foreach (Func<Task> attempt in invalid)
            Assert.Equal(OdAiErrorKind.InvalidConfiguration, (await Assert.ThrowsAsync<OdAiException>(attempt)).Kind);
        Assert.Empty(server.Requests);
    }

    [Theory]
    [InlineData("")]
    [InlineData(",\"tool_calls\":[]")]
    public async Task Existing_text_and_text_streaming_keep_the_same_request_contract(string toolCallsField)
    {
        string full = $$"""{"choices":[{"message":{"content":"Hello"{{toolCallsField}}},"finish_reason":"stop"}]}""";
        string delta = $$"""{"choices":[{"delta":{"content":"Hello"{{toolCallsField}}},"finish_reason":"stop"}]}""";
        var server = OpenAiProviderTests.Server();
        server.Reply = (request, _) => Task.FromResult(request.Json().GetProperty("stream").GetBoolean()
            ? TestServer.Stream($"data: {delta}", "", "data: [DONE]", "")
            : TestServer.Json(full));
        await using var context = await OpenAsync(server);
        using IChatClient regular = await context.CreateChatClientAsync(OpenAiProviderTests.Compatible);
        using IChatClient qualified = await context.CreateChatClientAsync(Target);
        foreach (IChatClient client in new[] { regular, qualified })
        {
            Assert.Equal("Hello", (await client.GetResponseAsync(TestServer.Messages)).Text);
            Assert.Equal("Hello", (await client.GetStreamingResponseAsync(TestServer.Messages).ToChatResponseAsync()).Text);
        }
        Assert.All(server.Requests, request =>
        {
            JsonElement body = request.Json();
            Assert.Equal(JsonValueKind.String, body.GetProperty("messages")[0].GetProperty("content").ValueKind);
            Assert.False(body.TryGetProperty("response_format", out _));
            Assert.False(body.TryGetProperty("tools", out _));
        });
    }

    [Theory]
    [InlineData("[]", "tool_calls")]
    [InlineData("{}", "stop")]
    public async Task Rejects_empty_tool_call_completion_and_malformed_tool_field(string toolCalls, string finishReason)
    {
        var server = Server($$"""{"choices":[{"message":{"tool_calls":{{toolCalls}}},"finish_reason":"{{finishReason}}"}]}""");
        await using var context = await OpenAsync(server);
        using IChatClient client = await context.CreateChatClientAsync(OpenAiProviderTests.Compatible);

        var error = await Assert.ThrowsAsync<OdAiException>(() => client.GetResponseAsync(TestServer.Messages));
        Assert.Equal(OdAiErrorKind.InvalidResponse, error.Kind);
    }

    private static Task<OdAiContext> OpenAsync(TestServer server) =>
        server.OpenAsync(new()
        {
            CredentialResolver = (_, _) => ValueTask.FromResult<OdAiCredential?>(
                new(OdAiCredentialKind.ApiKey, "extended-chat-fixture"))
        });

    private static TestServer Server(string body)
    {
        var server = OpenAiProviderTests.Server();
        server.Reply = (_, _) => Task.FromResult(TestServer.Json(body));
        return server;
    }

    private static ChatOptions StructuredOptions(string schema = Schema) =>
        new() { ResponseFormat = ChatResponseFormat.ForJsonSchema(ReadJson(schema), "weather") };

    private static string Completion(string content) =>
        JsonSerializer.Serialize(new { choices = new[] { new { message = new { content }, finish_reason = "stop" } } });

    private static JsonElement ReadJson(string text)
    {
        using JsonDocument document = JsonDocument.Parse(text);
        return document.RootElement.Clone();
    }

    internal static byte[] CreatePdf()
    {
        var pdf = new StringBuilder("%PDF-1.4\n");
        string[] objects =
        [
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 128 128] >>"
        ];
        var offsets = new List<int>();
        foreach (string body in objects)
        {
            offsets.Add(pdf.Length);
            pdf.Append(CultureInfo.InvariantCulture, $"{offsets.Count} 0 obj\n{body}\nendobj\n");
        }
        int crossReference = pdf.Length;
        pdf.Append("xref\n0 4\n0000000000 65535 f \n");
        foreach (int offset in offsets)
            pdf.Append(CultureInfo.InvariantCulture, $"{offset:0000000000} 00000 n \n");
        pdf.Append(CultureInfo.InvariantCulture, $"trailer\n<< /Size 4 /Root 1 0 R >>\nstartxref\n{crossReference}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(pdf.ToString());
    }
}
