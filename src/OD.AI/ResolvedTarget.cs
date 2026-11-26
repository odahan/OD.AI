using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.AI;

namespace OD.AI;

/// <summary>Stores a validated provider, endpoint, authentication, and request defaults.</summary>
internal sealed record ResolvedTarget(ChatProvider Provider, Uri Endpoint, string Model, TimeSpan Timeout,
    ChatOptions? Defaults, string? CredentialReference)
{
    private static readonly Uri LoopbackEndpoint = new("http://127.0.0.1:11434/");
    private static readonly Uri OfficialOpenAiEndpoint = new("https://api.openai.com/v1/");
    private static readonly Uri OfficialTypeSafeEndpoint = new("https://api.typesafe.ai/");
    private static readonly Uri OfficialCohereEndpoint = new("https://api.cohere.com/");
    private static readonly Uri OfficialElevenLabsEndpoint = new("https://api.elevenlabs.io/");
    private static readonly Uri OfficialClaudeEndpoint = new("https://api.anthropic.com/");
    private static readonly TimeSpan MaximumTimeout = TimeSpan.FromMilliseconds(uint.MaxValue - 1);

    internal static ResolvedTarget Create(ChatTarget target, bool allowPrivateHttp, bool allowPrivateHttpHostNames = false)
    {
        if (target is null || !Enum.IsDefined(target.Provider) || string.IsNullOrWhiteSpace(target.Model) ||
            target.Model.Any(char.IsWhiteSpace))
            throw Invalid("Select a provider and an explicit model.");

        if (target.RequestTimeout <= TimeSpan.Zero || target.RequestTimeout > MaximumTimeout)
            throw Invalid("The operation deadline must be positive and supported.");

        string? credentialReference = ValidateAuthentication(target);
        Uri endpoint = target.Provider switch
        {
            ChatProvider.Ollama => target.Endpoint ?? LoopbackEndpoint,
            ChatProvider.OpenAi or ChatProvider.ChatGptAccount => target.Endpoint ?? OfficialOpenAiEndpoint,
            ChatProvider.TypeSafe => target.Endpoint ?? OfficialTypeSafeEndpoint,
            ChatProvider.Cohere => target.Endpoint ?? OfficialCohereEndpoint,
            ChatProvider.ElevenLabs => target.Endpoint ?? OfficialElevenLabsEndpoint,
            ChatProvider.Claude => target.Endpoint ?? OfficialClaudeEndpoint,
            _ => target.Endpoint ?? throw Invalid("An explicit OpenAI-compatible endpoint is required.")
        };

        bool permitPrivateHttp = allowPrivateHttp && credentialReference is null;
        endpoint = NormalizeEndpoint(endpoint, permitPrivateHttp, permitPrivateHttp && allowPrivateHttpHostNames);
        bool officialHost = endpoint.IdnHost.TrimEnd('.').Equals(OfficialOpenAiEndpoint.IdnHost, StringComparison.OrdinalIgnoreCase);
        if (target.Provider is ChatProvider.OpenAi or ChatProvider.ChatGptAccount && endpoint != OfficialOpenAiEndpoint ||
            target.Provider == ChatProvider.OpenAiCompatible && officialHost)
            throw Invalid("Use the official OpenAI provider only with its official API endpoint.");
        if (target.Provider == ChatProvider.TypeSafe && endpoint != OfficialTypeSafeEndpoint)
            throw Invalid("Use the TypeSafe provider with its official API endpoint.");
        if (target.Provider == ChatProvider.Cohere && endpoint != OfficialCohereEndpoint)
            throw Invalid("Use the Cohere provider with its official API endpoint.");
        if (target.Provider == ChatProvider.ElevenLabs && endpoint != OfficialElevenLabsEndpoint)
            throw Invalid("Use the ElevenLabs provider with its official API endpoint.");
        if (target.Provider == ChatProvider.Claude && endpoint != OfficialClaudeEndpoint)
            throw Invalid("Use the Claude provider with its official API endpoint.");

        ChatOptions? defaults = target.Defaults?.Clone();
        if (target.Provider == ChatProvider.Ollama)
            OllamaRequestOptions.Validate(defaults, target.Model);
        else if (target.Provider == ChatProvider.ChatGptAccount)
            ChatGptTransport.ValidateOptions(defaults, target.Model);
        else if (target.Provider == ChatProvider.Claude)
            ClaudeRequest.ValidateOptions(defaults, target.Model, allowAdvanced: false);
        else if (target.Provider is ChatProvider.TypeSafe or ChatProvider.Cohere or ChatProvider.ElevenLabs)
        {
            if (defaults is not null)
                throw Invalid("This provider target does not accept chat options.");
        }
        else
            OpenAiRequestOptions.Validate(defaults, target.Model);

        return new ResolvedTarget(target.Provider, endpoint, target.Model, target.RequestTimeout, defaults, credentialReference);
    }

    private static string? ValidateAuthentication(ChatTarget target)
    {
        if (!Enum.IsDefined(target.Authentication) ||
            target.Provider == ChatProvider.Ollama && target.Authentication != ChatAuthentication.None ||
            target.Provider is ChatProvider.OpenAi or ChatProvider.TypeSafe or ChatProvider.Cohere or ChatProvider.ElevenLabs or ChatProvider.Claude &&
                target.Authentication != ChatAuthentication.ApiKey ||
            (target.Provider == ChatProvider.ChatGptAccount) != (target.Authentication == ChatAuthentication.AccountSession))
            throw Invalid("The authentication mode is incompatible with the selected provider.");

        string? reference = target.CredentialReference;
        if (target.Authentication == ChatAuthentication.None)
        {
            if (reference is not null)
                throw Invalid("An anonymous target cannot specify a credential reference.");

            return null;
        }

        if (string.IsNullOrWhiteSpace(reference) || reference.Any(char.IsControl) ||
            target.Authentication == ChatAuthentication.ApiKey && reference.StartsWith("openai-account-", StringComparison.OrdinalIgnoreCase))
            throw Invalid("Specify an opaque credential reference for this target.");

        return reference;
    }

    private static Uri NormalizeEndpoint(Uri endpoint, bool allowPrivateHttp, bool allowPrivateHttpHostNames)
    {
        if (!endpoint.IsAbsoluteUri || endpoint.Host.Length == 0 || endpoint.Port <= 0 ||
            endpoint.UserInfo.Length != 0 || endpoint.Query.Length != 0 || endpoint.Fragment.Length != 0 ||
            (endpoint.Scheme != Uri.UriSchemeHttps && endpoint.Scheme != Uri.UriSchemeHttp))
            throw InvalidEndpoint();

        if (endpoint.AbsolutePath.Contains("%2f", StringComparison.OrdinalIgnoreCase) ||
            endpoint.AbsolutePath.Contains("%5c", StringComparison.OrdinalIgnoreCase) ||
            endpoint.AbsolutePath.Contains("%25", StringComparison.OrdinalIgnoreCase))
            throw InvalidEndpoint();

        if (endpoint.Scheme == Uri.UriSchemeHttp)
        {
            if (endpoint.IdnHost.Equals("localhost", StringComparison.OrdinalIgnoreCase))
                endpoint = new UriBuilder(endpoint) { Host = "127.0.0.1" }.Uri;
            else if (IPAddress.TryParse(endpoint.DnsSafeHost, out IPAddress? address))
            {
                if (!IPAddress.IsLoopback(address) && !(allowPrivateHttp && IsPrivate(address)))
                    throw InvalidEndpoint();
            }
            else if (!allowPrivateHttpHostNames || endpoint.HostNameType != UriHostNameType.Dns)
            {
                throw InvalidEndpoint();
            }
        }

        return endpoint.AbsolutePath.EndsWith('/')
            ? endpoint
            : new UriBuilder(endpoint) { Path = endpoint.AbsolutePath + "/" }.Uri;
    }

    internal static bool IsPrivate(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();

        byte[] bytes = address.GetAddressBytes();
        return address.AddressFamily == AddressFamily.InterNetwork
            ? bytes[0] == 10 || (bytes[0] == 172 && bytes[1] is >= 16 and <= 31) ||
              (bytes[0] == 192 && bytes[1] == 168)
            : (bytes[0] & 0xfe) == 0xfc;
    }

    private static OdAiException InvalidEndpoint() => Invalid("The endpoint is invalid or its transport is not permitted.");

    private static OdAiException Invalid(string message) => new(OdAiErrorKind.InvalidConfiguration, message);
}

