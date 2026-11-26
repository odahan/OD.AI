using System.Net;
using System.Text.Json;

namespace OD.AI;

/// <summary>Shares destination and error handling for the ElevenLabs speech adapters.</summary>
internal static class ElevenLabsSpeech
{
    internal static ProviderHttpClient CreateTransport(ResolvedTarget target, Func<HttpMessageHandler> handlerFactory,
        OdAiCredentialResolver? resolver, EventPump? events, string path, OdAiOperation operation)
    {
        if (target.Provider != ChatProvider.ElevenLabs)
            throw new OdAiException(OdAiErrorKind.CapabilityUnsupported, "The selected provider has no OD.AI speech adapter.");

        return new ProviderHttpClient(target, handlerFactory, resolver, events, path, operation, OdAiOperation.ReleaseSpeechClient);
    }

    internal static async Task<OdAiException> ClassifyFailureAsync(HttpResponseMessage response, CancellationToken token)
    {
        HttpStatusCode status = response.StatusCode;
        if (status == HttpStatusCode.PaymentRequired)
            return new(OdAiErrorKind.QuotaExceeded, "The speech provider requires available credits.", status);

        if (status == HttpStatusCode.NotFound)
        {
            try
            {
                using JsonDocument body = await ProviderHttpClient.ReadJsonAsync(response, token).ConfigureAwait(false);
                if (body.RootElement.ValueKind == JsonValueKind.Object &&
                    body.RootElement.TryGetProperty("detail", out JsonElement detail) && detail.ValueKind == JsonValueKind.Object &&
                    (HasVoiceNotFoundCode(detail, "code") || HasVoiceNotFoundCode(detail, "status")))
                    return new(OdAiErrorKind.VoiceNotFound, "The provider could not find the requested speech voice.", status);
            }
            catch (JsonException)
            {
                // A provider may return a non-JSON error body.
            }
        }

        return OpenAiChatResponse.Error(null, status);
    }

    private static bool HasVoiceNotFoundCode(JsonElement detail, string property) =>
        detail.TryGetProperty(property, out JsonElement code) && code.ValueKind == JsonValueKind.String &&
        code.GetString() == "voice_not_found";
}
