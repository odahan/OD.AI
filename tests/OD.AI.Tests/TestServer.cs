using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace OD.AI.Tests;

/// <summary>A transport double that records destinations, payloads, execution threads, and cleanup.</summary>
internal sealed class TestServer
{
    internal const string Full = """{"model":"test","done":true,"done_reason":"stop","message":{"role":"assistant","content":"Hello"}}""";
    internal const string Fragment = """{"model":"test","done":false,"message":{"role":"assistant","content":"Hel"}}""";
    internal const string Metadata = """{"model":"test","done":false,"message":{"role":"assistant","content":""}}""";
    internal const string Final = """{"model":"test","done":true,"done_reason":"stop","message":{"role":"assistant","content":"lo"}}""";
    internal static readonly ChatMessage[] Messages = [new(ChatRole.User, "synthetic secret test prompt")];

    internal ConcurrentQueue<ObservedRequest> Requests { get; } = new();
    internal ConcurrentQueue<int> Disposals { get; } = new();
    internal Func<ObservedRequest, CancellationToken, Task<HttpResponseMessage>> Reply { get; set; } =
        (_, _) => Task.FromResult(Json(Full));

    internal Task<OdAiContext> OpenAsync(OdAiOptions? options = null) =>
        OdAiContext.OpenAsync(options, () => new Handler(this));

    internal static HttpResponseMessage Json(string text, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(text, Encoding.UTF8, "application/json") };

    internal static HttpResponseMessage Stream(params string[] lines) =>
        Json(string.Join('\n', lines) + '\n');

    internal static HttpResponseMessage Stream(System.IO.Stream stream) =>
        new(HttpStatusCode.OK) { Content = new StreamContent(stream) };

    internal sealed record ObservedRequest(HttpMethod Method, Uri Uri, string? Body, int Thread, string? Authorization)
    {
        internal string? ApiKey { get; init; }
        internal string? AnthropicVersion { get; init; }
        internal string? ContentType { get; init; }
        internal byte[]? BinaryBody { get; init; }

        internal JsonElement Json()
        {
            using var document = JsonDocument.Parse(Body!);
            return document.RootElement.Clone();
        }
    }

    /// <summary>Records each request before delegating to the fixture.</summary>
    private sealed class Handler(TestServer owner) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            int thread = Environment.CurrentManagedThreadId;
            string? contentType = request.Content?.Headers.ContentType?.MediaType;
            byte[]? binaryBody = contentType == "multipart/form-data"
                ? await request.Content!.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false)
                : null;
            string? body = request.Content is null ? null :
                await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            var observed = new ObservedRequest(request.Method, request.RequestUri!, body, thread, request.Headers.Authorization?.ToString())
            {
                ApiKey = request.Headers.TryGetValues("xi-api-key", out var keys) ||
                    request.Headers.TryGetValues("x-api-key", out keys) ? keys.Single() : null,
                AnthropicVersion = request.Headers.TryGetValues("anthropic-version", out var versions) ? versions.Single() : null,
                ContentType = contentType,
                BinaryBody = binaryBody
            };
            owner.Requests.Enqueue(observed);
            return await owner.Reply(observed, cancellationToken).ConfigureAwait(false);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                owner.Disposals.Enqueue(Environment.CurrentManagedThreadId);
            base.Dispose(disposing);
        }
    }
}

/// <summary>Provides an optional prefix and blocks the following read until released or cancelled.</summary>
internal sealed class PausedStream(string prefix, string suffix) : Stream
{
    private readonly MemoryStream _prefix = new(Encoding.UTF8.GetBytes(prefix));
    private readonly MemoryStream _suffix = new(Encoding.UTF8.GetBytes(suffix));
    internal TaskCompletionSource Reading { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal TaskCompletionSource Continue { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal TaskCompletionSource CancellationObserved { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    public override void Flush() => throw new NotSupportedException();

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        int count = _prefix.Read(buffer.Span);
        if (count != 0)
            return count;

        Reading.TrySetResult();
        try
        {
            await Continue.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            CancellationObserved.TrySetResult();
            throw;
        }
        return _suffix.Read(buffer.Span);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _prefix.Dispose();
            _suffix.Dispose();
        }
        base.Dispose(disposing);
    }
}

