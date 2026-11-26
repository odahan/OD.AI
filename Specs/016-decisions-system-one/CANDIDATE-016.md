# Local candidate of LOT-016

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Identified Result

The [local feed](../../artifacts/lot-016/feed) contains `OD.AI` and `OD.AI.Wpf` in version `0.4.0-preview.6`. The [SHA-256 manifest](../../artifacts/lot-016/manifest-sha256.txt) identifies the packages, the probe, and the logs. The OD.AI library executed by the probe has the same footprint as that of the package.

## Exercised Contract

- **REQ-016-001.** Acquisition by explicit target, alias memory or persistent profile. The target and the model are fixed at acquisition. A TypeSafe key is resolved at the time of the call. The capabilities catalog indicates the documentary proof level for each route.
- **REQ-016-002.** `ChooseAsync` returns the proposed option, its probabilities, and the confidence. `AskBinaryAsync` returns the probability of an affirmative response. `ScoreAsync` returns an eventually fractional score and its probabilities in the order of the scale. The probe also verifies the classification of refusal, unavailable operation, invalid response, delay, and cancellation.

| Provider | Represented Destination | Fixture Model | Represented Access |
| --- | --- | --- | --- |
| TypeSafe | `https://api.typesafe.ai/v1/systemone` | `jev-latest`, returned identifier `jev-1.14.0` in the fixture | Dummy host API Key |
| Local Ollama | `http://127.0.0.1:11434/v1/systemone` | `nimble`, documented contract for Ollama 0.35.0 or later | Anonymous |

The fixtures simulate both services. The actually installed version of Ollama, the rights of a TypeSafe account, and the effective access to the model were not tested. [TypeSafe Contract](https://api.typesafe.ai/openapi.json) · [Ollama Contract](https://docs.ollama.com/capabilities/decision).

## Autonomous qualification

The Release compilation succeeded, with `NU1900` warnings due to the unavailability of the NuGet audit index. The 120 tests (116 core, including 12 for System One, and 4 WPF) and the eight probe paths passed. [Compilation](../../artifacts/lot-016/build.txt) · [Tests](../../artifacts/lot-016/test.txt) · [Probe](../../artifacts/lot-016/probe.txt) · [Probe Sources](../../tests/OD.AI.DecisionProbe/Program.cs).

To evaluate **G-016-002**, run the command below from the root and consult the [example and limits per target](../../src/OD.AI/Package.md#guided-decisions).

```powershell
dotnet artifacts/lot-016/decision-probe/OD.AI.DecisionProbe.dll
```
