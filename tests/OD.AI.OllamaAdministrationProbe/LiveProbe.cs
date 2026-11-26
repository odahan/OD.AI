using OD.AI;

/// <summary>Runs the separate human qualification on an explicitly authorized engine and tag.</summary>
internal static class LiveProbe
{
    internal static async Task<int> RunAsync(string[] args, string? libraryVersion)
    {
        if (args is not ["--live", var address, var model, var version, "--allow-engine-changes"] ||
            !Uri.TryCreate(address, UriKind.Absolute, out Uri? endpoint))
        {
            Console.Error.WriteLine("Usage: --live <engine-URI> <model:tag> <engine-version> --allow-engine-changes");
            return 2;
        }

        using var cancellation = new CancellationTokenSource();
        ConsoleCancelEventHandler stop = (_, signal) => { signal.Cancel = true; cancellation.Cancel(); };
        Console.CancelKeyPress += stop;
        try
        {
            CancellationToken token = cancellation.Token;
            ChatTarget target = new(ChatProvider.Ollama, model)
            {
                Endpoint = endpoint,
                RequestTimeout = TimeSpan.FromMinutes(15)
            };
            await using var context = await OdAi.OpenAsync(cancellationToken: token);
            await using var observerContext = await OdAi.OpenAsync(cancellationToken: token);
            await using var observer = await observerContext.CreateOllamaModelAdministratorAsync(target, cancellationToken: token);
            Uri destination = (await observer.GetInventoryAsync(token)).Resident.Source;
            string actual = await observer.GetEngineVersionAsync(token);
            if (!string.Equals(actual, version, StringComparison.Ordinal))
                throw new InvalidOperationException($"Expected engine {version}, observed {actual}.");

            Console.WriteLine($"OD.AI {libraryVersion}, engine {actual}, model {model}, residence source {destination}");
            OllamaModelObservation before = (await observer.InspectAsync(token)).Observation;
            WriteState("Initial observer", before);
            if (before.Installed == OllamaModelPresence.Unknown || before.Resident != OllamaModelPresence.Absent)
                throw new InvalidOperationException("The qualification needs an observable engine and a test tag that is initially nonresident.");

            await using var admin = await context.CreateOllamaModelAdministratorAsync(target,
                (request, _) => ValueTask.FromResult(request.Model == model &&
                    new Uri(request.Endpoint, "api/ps") == destination), token);
            var pull = await admin.PullAsync(new ConsoleProgress(), cancellationToken: token);
            WriteState("After pull", pull.Observation);
            Ensure(pull.DesiredStateObserved == true, "Pull acknowledgement was received without an observed installed model.");

            using var first = await context.CreateChatClientAsync(target, token);
            using var second = await observerContext.CreateChatClientAsync(target, token);
            var beforeLoad = (await observer.InspectAsync(token)).Observation;
            Ensure(beforeLoad.Resident == OllamaModelPresence.Absent, "Client acquisition must leave the test tag nonresident.");
            var load = await admin.LoadAsync(new(4096, TimeSpan.FromMinutes(2)), cancellationToken: token);
            WriteState("After explicit load", load.Observation);
            Ensure(load.Observation.Resident == OllamaModelPresence.Present, "The model was not observed in residence after load.");
            first.Dispose();
            var afterDispose = (await observer.InspectAsync(token)).Observation;
            Ensure(afterDispose.Resident == OllamaModelPresence.Present, "Disposal did not preserve the observed resident state.");
            var unload = await admin.UnloadAsync(cancellationToken: token);
            WriteState("After explicit unload", unload.Observation);

            for (int attempt = 0; attempt < 10; attempt++)
            {
                var state = (await observer.InspectAsync(token)).Observation;
                WriteState("Independent observer", state);
                if (state.Resident == OllamaModelPresence.Absent && state.Installed == OllamaModelPresence.Present)
                    return 0;
                await Task.Delay(TimeSpan.FromSeconds(1), token);
            }
            throw new InvalidOperationException("The observer did not confirm the model was unloaded within the observation interval.");
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine("Local waiting was cancelled. Inspect the engine independently to observe its state.");
            return 1;
        }
        catch (OdAiException error)
        {
            Console.Error.WriteLine($"{error.Kind}: {error.Message}");
            return 1;
        }
        catch (InvalidOperationException error)
        {
            Console.Error.WriteLine(error.Message);
            return 1;
        }
        finally
        {
            Console.CancelKeyPress -= stop;
        }
    }

    private static void Ensure(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void WriteState(string label, OllamaModelObservation observation)
    {
        Console.WriteLine($"{label}: installed={observation.Installed}, resident={observation.Resident}, " +
            $"observed={observation.Inventory.Resident.ObservedAt:O}");
        foreach (OllamaInventoryEntry entry in observation.Inventory.Resident.Models ?? [])
        {
            if (entry.Model == observation.Model)
                Console.WriteLine($"  Digest={entry.Digest}; context={entry.ContextLength}; VRAM={entry.VramBytes}; expires={entry.ExpiresAt:O}");
        }
    }

    private sealed class ConsoleProgress : IProgress<OllamaPullProgress>
    {
        public void Report(OllamaPullProgress value) =>
            Console.WriteLine($"Pull: {value.Status} {value.CompletedBytes}/{value.TotalBytes}");
    }
}
