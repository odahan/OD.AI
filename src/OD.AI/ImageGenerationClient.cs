using System.Buffers.Binary;
using System.Text.Json;

namespace OD.AI;

/// <summary>Generates a single raster image from text using the selected provider and model.</summary>
public sealed class ImageGenerationClient : IAsyncDisposable
{
    private const string QualifiedModel = "gpt-image-2.6-flare";
    private readonly string _model;
    private readonly ProviderHttpClient _transport;

    internal ImageGenerationClient(ResolvedTarget target, Func<HttpMessageHandler> handlerFactory,
        OdAiCredentialResolver? resolver, EventPump? events)
    {
        CapabilityAssessment capability = Describe(target);
        if (capability.Status != CapabilityStatus.Supported)
            throw new OdAiException(OdAiErrorKind.CapabilityUnsupported, capability.Provenance);

        _model = target.Model;
        _transport = new ProviderHttpClient(target, handlerFactory, resolver, events, "images/generations",
            OdAiOperation.GenerateImage, OdAiOperation.ReleaseImageGenerationClient);
    }

    internal static CapabilityAssessment Describe(ResolvedTarget target) =>
        target.Provider == ChatProvider.OpenAi && target.Model == QualifiedModel
            ? new(CapabilityStatus.Supported, "OD.AI supports OpenAI Images for gpt-image-2.6-flare. Account access is not probed.")
            : new(CapabilityStatus.Unsupported, "OD.AI image generation requires the official OpenAI API and gpt-image-2.6-flare.");

    /// <summary>Generates one buffered image. Its bytes remain available after client disposal.</summary>
    /// <param name="prompt">A nonblank text description of at most 32,000 UTF-16 code units.</param>
    /// <param name="size">One of the supported output dimensions.</param>
    /// <param name="format">The raster encoding for the output.</param>
    /// <param name="cancellationToken">Cancels validation, credential resolution, or the request and response read.</param>
    public Task<GeneratedImage> GenerateAsync(string prompt, ImageGenerationSize size = ImageGenerationSize.Square,
        ImageOutputFormat format = ImageOutputFormat.Png, CancellationToken cancellationToken = default) =>
        _transport.RunAsync(async token =>
        {
            if (string.IsNullOrWhiteSpace(prompt) || prompt.Length > 32_000)
                throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Supply a nonblank image prompt of at most 32,000 UTF-16 code units.");

            string dimensions = size switch
            {
                ImageGenerationSize.Square => "1024x1024",
                ImageGenerationSize.Portrait => "1024x1536",
                ImageGenerationSize.Landscape => "1536x1024",
                _ => throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Select a supported image size.")
            };
            (string encoding, string mediaType) = format switch
            {
                ImageOutputFormat.Png => ("png", "image/png"),
                ImageOutputFormat.Jpeg => ("jpeg", "image/jpeg"),
                ImageOutputFormat.WebP => ("webp", "image/webp"),
                _ => throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Select a supported image format.")
            };

            var payload = new RequestBody(_model, prompt, dimensions, encoding, N: 1);
            using JsonDocument response = await _transport.PostAsync(payload, ClassifyFailureAsync, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            return new GeneratedImage(ReadImage(response.RootElement, dimensions, encoding, format), mediaType);
        }, cancellationToken);

    /// <summary>Cancels outstanding generation requests and releases the transport.</summary>
    public ValueTask DisposeAsync() => _transport.DisposeAsync();

    private static byte[] ReadImage(JsonElement root, string dimensions, string encoding, ImageOutputFormat format)
    {
        if (OpenAiChatResponse.TryProperty(root, "error", out _))
            throw OpenAiChatResponse.Error(OpenAiChatResponse.ErrorCode(root));

        if (!MatchesWhenPresent(root, "size", dimensions) || !MatchesWhenPresent(root, "output_format", encoding) ||
            !OpenAiChatResponse.TryProperty(root, "data", out JsonElement images) ||
            images.ValueKind != JsonValueKind.Array || images.GetArrayLength() != 1 ||
            !OpenAiChatResponse.TryProperty(images[0], "b64_json", out JsonElement image) ||
            image.ValueKind != JsonValueKind.String || !image.TryGetBytesFromBase64(out byte[]? bytes) ||
            !HasImageSignature(bytes, format))
            throw new OdAiException(OdAiErrorKind.InvalidResponse, "The provider did not return one image in the requested format.");

        return bytes;
    }

    private static bool MatchesWhenPresent(JsonElement root, string name, string expected) =>
        !OpenAiChatResponse.TryProperty(root, name, out JsonElement value) ||
        (value.ValueKind == JsonValueKind.String && value.ValueEquals(expected));

    private static bool HasImageSignature(ReadOnlySpan<byte> bytes, ImageOutputFormat format) => format switch
    {
        ImageOutputFormat.Png => bytes.Length >= 45 && bytes[0] == 0x89 && bytes[1..8].SequenceEqual("PNG\r\n\x1a\n"u8) &&
            bytes[12..16].SequenceEqual("IHDR"u8) && bytes[^8..^4].SequenceEqual("IEND"u8),
        ImageOutputFormat.Jpeg => bytes.Length >= 6 && bytes[0] == 0xff && bytes[1] == 0xd8 && bytes[2] == 0xff &&
            bytes[^2] == 0xff && bytes[^1] == 0xd9,
        ImageOutputFormat.WebP => bytes.Length >= 20 && bytes.StartsWith("RIFF"u8) && bytes[8..12].SequenceEqual("WEBP"u8) &&
            BinaryPrimitives.ReadUInt32LittleEndian(bytes[4..8]) == bytes.Length - 8 &&
            (bytes[12..16].SequenceEqual("VP8 "u8) || bytes[12..16].SequenceEqual("VP8L"u8) || bytes[12..16].SequenceEqual("VP8X"u8)),
        _ => false
    };

    private static async Task<OdAiException> ClassifyFailureAsync(HttpResponseMessage response, CancellationToken token)
    {
        string? code = null;
        try
        {
            using JsonDocument body = await ProviderHttpClient.ReadJsonAsync(response, token).ConfigureAwait(false);
            code = OpenAiChatResponse.ErrorCode(body.RootElement);
        }
        catch (JsonException)
        {
            // The HTTP status still classifies errors without a JSON body.
        }

        return OpenAiChatResponse.Error(code, response.StatusCode);
    }

    private sealed record RequestBody(string Model, string Prompt, string Size, string OutputFormat, int N);
}

/// <summary>Identifies the supported image dimensions.</summary>
public enum ImageGenerationSize
{
    /// <summary>1024 × 1024 pixels.</summary>
    Square,
    /// <summary>1024 × 1536 pixels.</summary>
    Portrait,
    /// <summary>1536 × 1024 pixels.</summary>
    Landscape
}

/// <summary>Identifies the raster encoding of a generated image.</summary>
public enum ImageOutputFormat
{
    /// <summary>PNG encoding.</summary>
    Png,
    /// <summary>JPEG encoding.</summary>
    Jpeg,
    /// <summary>WebP encoding.</summary>
    WebP
}

/// <summary>Buffered image data and its media type.</summary>
/// <param name="Bytes">The encoded image bytes, independent of the client lifetime.</param>
/// <param name="MediaType">The media type of the encoded image.</param>
public sealed record GeneratedImage(ReadOnlyMemory<byte> Bytes, string MediaType);
