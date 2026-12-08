using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.AI;

namespace OD.AI;

/// <summary>Creates transports without performing provider requests or resolving credentials.</summary>
internal static class ProviderFactory
{
    internal static IChatClient Acquire(ResolvedTarget target, Func<HttpMessageHandler> handlerFactory,
        OdAiCredentialResolver? resolver, EventPump? events, ChatGptAccountSession? chatGptAccount = null) =>
        new ProviderChatClient(target, CreateTransport(target, handlerFactory, resolver, chatGptAccount), events);

    internal static IProviderTransport CreateTransport(ResolvedTarget target, Func<HttpMessageHandler> handlerFactory,
        OdAiCredentialResolver? resolver, ChatGptAccountSession? chatGptAccount = null)
    {
        ProviderCapabilities.RequireRoute(ProviderCapabilities.For(target.Provider).Chat);

        if (target.Provider == ChatProvider.ChatGptAccount)
        {
            if (chatGptAccount is null)
                throw new OdAiException(OdAiErrorKind.ProviderDisabled,
                    "Sign in with ChatGPT requires an eligible application context and protected session storage.");

            return new ChatGptTransport(target, handlerFactory, chatGptAccount);
        }

        if (target.CredentialReference is not null && resolver is null)
            throw new OdAiException(OdAiErrorKind.InvalidConfiguration, "Configure a host API-key resolver for this target.");

        handlerFactory = PinPrivateHttp(target, handlerFactory);
        return target.Provider switch
        {
            ChatProvider.Ollama => new OllamaTransport(target, handlerFactory),
            ChatProvider.Claude => new ClaudeTransport(target, handlerFactory, resolver!),
            _ => new OpenAiTransport(target, handlerFactory, resolver)
        };
    }

    internal static Func<HttpMessageHandler> PinPrivateHttp(ResolvedTarget target, Func<HttpMessageHandler> handlerFactory,
        Func<string, CancellationToken, Task<IPAddress[]>>? resolveAddresses = null)
    {
        if (target.Endpoint.Scheme == Uri.UriSchemeHttp && target.Endpoint.HostNameType == UriHostNameType.Dns)
        {
            return () =>
            {
                HttpMessageHandler handler = handlerFactory();
                HttpMessageHandler primary = handler is ResponseLimitHandler limit ? limit.InnerHandler! : handler;
                if (primary is SocketsHttpHandler sockets)
                    sockets.ConnectCallback = (context, token) =>
                        ConnectToPrivateAddressAsync(context, resolveAddresses ?? Dns.GetHostAddressesAsync, token);
                return handler;
            };
        }

        return handlerFactory;
    }

    private static async ValueTask<Stream> ConnectToPrivateAddressAsync(SocketsHttpConnectionContext context,
        Func<string, CancellationToken, Task<IPAddress[]>> resolveAddresses, CancellationToken token)
    {
        IPAddress[] addresses = await resolveAddresses(context.DnsEndPoint.Host, token).ConfigureAwait(false);
        IPAddress[] permitted = addresses.Where(address => IPAddress.IsLoopback(address) || ResolvedTarget.IsPrivate(address)).ToArray();
        if (permitted.Length == 0 || permitted.Length != addresses.Length)
            throw new HttpRequestException("The configured HTTP host did not resolve exclusively to private addresses.");

        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(permitted, context.DnsEndPoint.Port, token).ConfigureAwait(false);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    internal static HttpMessageHandler CreateHandler() => new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        UseProxy = false
    };

    internal static HttpMessageHandler CreateBoundedHandler() =>
        new ResponseLimitHandler(CreateHandler(), ResponseLimitHandler.DefaultMaxBytes);

    internal static string Name(ChatProvider provider) => provider switch
    {
        ChatProvider.Ollama => "ollama",
        ChatProvider.OpenAi => "openai",
        ChatProvider.ChatGptAccount => "chatgpt-account",
        ChatProvider.TypeSafe => "typesafe",
        ChatProvider.Cohere => "cohere",
        ChatProvider.ElevenLabs => "elevenlabs",
        ChatProvider.Claude => "anthropic",
        _ => "openai-compatible"
    };

    internal static ChatCapabilities Describe(ResolvedTarget target)
    {
        ChatProvider provider = target.Provider;
        CapabilityAssessment declared = ProviderCapabilities.For(provider).Chat;
        if (provider == ChatProvider.Claude)
            return ClaudeRequest.Describe(target.Model, declared);

        bool extended = OpenAiExtendedChat.Supports(target);
        var outsideScope = new CapabilityAssessment(CapabilityStatus.Unsupported, "OD.AI has no advanced chat contract for the selected target.");
        var buffered = extended
            ? new CapabilityAssessment(CapabilityStatus.Supported, "OpenAI Chat Completions on the qualified model supports complete responses for this capability.")
            : outsideScope;
        var modelDependent = new CapabilityAssessment(CapabilityStatus.Unknown, "Temperature depends on the selected model and endpoint.");
        var temperature = (declared.Status, provider) switch
        {
            (CapabilityStatus.Unsupported, _) => declared,
            (_, ChatProvider.ChatGptAccount) => new CapabilityAssessment(CapabilityStatus.Unsupported,
                "ChatGPT account requests do not accept temperature."),
            _ => modelDependent
        };
        return new ChatCapabilities(declared, declared, declared, buffered, temperature, buffered)
        {
            ImageInput = extended
                ? new(CapabilityStatus.Supported, "The qualified OpenAI target accepts inline PNG and JPEG.")
                : outsideScope,
            DocumentInput = extended
                ? new(CapabilityStatus.Supported, "The qualified OpenAI target accepts inline PDF.")
                : outsideScope
        };
    }
}

