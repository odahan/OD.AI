using System.Net.Http.Headers;

namespace OD.AI;

/// <summary>Resolves only usable API keys without exposing resolver or credential details.</summary>
internal static class ApiKeyResolution
{
    internal static async ValueTask<string> ResolveAsync(OdAiCredentialResolver resolver, string reference, CancellationToken token)
    {
        OdAiCredential? credential;
        try
        {
            credential = await resolver(reference, token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            throw Unavailable();
        }

        token.ThrowIfCancellationRequested();
        if (credential?.Kind != OdAiCredentialKind.ApiKey || string.IsNullOrWhiteSpace(credential.Value) ||
            !AuthenticationHeaderValue.TryParse("Bearer " + credential.Value, out var header) ||
            header.Parameter != credential.Value || credential.Value.Any(character => character is < '!' or > '~'))
            throw Unavailable();

        return credential.Value;
    }

    private static OdAiException Unavailable() =>
        new(OdAiErrorKind.CredentialUnavailable, "The host did not provide a valid API key for this target.");
}
