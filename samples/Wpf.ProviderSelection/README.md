# Wpf.ProviderSelection

Configure the providers offered by the host.

Run from the repository root.

```powershell
dotnet run --project samples/Wpf.ProviderSelection
```

## Prerequisites

Windows with the .NET 10 desktop runtime. No provider request is sent.

## Expected result

A dropdown containing only Ollama and OpenAI-compatible choices.

## Source

[Program.cs](Program.cs) · [Host support](../_Shared/WpfSampleHost.cs)
