# Convergence — LOT-001

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

Closed at: 2026-11-25T00:25:29  
Closed by: Olivier (owner of OD.AI)  
Decision: Acceptance of closure in the chat of November 25, 2026.  
Convergence: TOTAL

## Result obtained

The [OD.AI candidate 0.1.0-preview.1](CANDIDATE-001.md), NuGet package SHA-256 `B9CF5194D62153669E3C9998F652858DC757C6318E0A707064AEC610FBFBA653`, delivers the .NET 10 core and the Ollama adapter. The integration examples and the [additional translation consumer](../../artifacts/lot-001/feed/GraniteTranslate.exe), SHA-256 `769BE94D68F25FE0C308BDC369FD298D90A33B6C4E75EC0D75A7D7B8EA92C078`, accompany this candidate.

## Differences from active requirements

The active requirements of [SPEC-001](SPEC-001.md) are satisfied.

| Requirement | Satisfaction and proof |
| --- | --- |
| REQ-001-001 | The independent .NET 10 consumer installed from the package acquires the standard client in one instruction. See G-001-001 for the graph, acquisition without provider access, and the consumption probe. |
| REQ-001-002 | Common adapter for loopback and network, destination and model validation, reachability and distinct catalogs. Preliminary refusals and absence of fallback verified by G-001-002. |
| REQ-001-003 | Memory alias and snapshot of options. Update, zero, false, omission, and missing alias tested by G-001-003. |
| REQ-001-004 | The STA probe demonstrates the caller's progress during a blocked flow and the continuation of an independent call. Cancellation is verified by G-001-003 and G-001-004. |
| REQ-001-005 | Complete response, streaming, distinction of ends, stop without retry, and unique asynchronous release. Interoperability with MAF 1.22.0 verified by G-001-004. |
| REQ-001-006 | Correlated structured events, first visible text, and redaction. G-001-005 tests the loss count and independence from the hook. |

## Essential gate results

The five automatic gates are `PASS` on the identified NuGet, with 22 tests and a consumption probe of the installed package. G-001-006 records human acceptance after the translation consumer test. The detail of the reported test and additional evidence appears in [GATES-001](GATES-001.md).

## Findings disposition

F-001-001 to F-001-004 are resolved locally. The findings concern the common adapter, transport ownership, first text measurement, and cancelable reading. See [FINDINGS-001](FINDINGS-001.md).

## Residual work

Extensions and migrations fall under planned lots. The next nominal lot is [LOT-002 — OpenAI API and compatible endpoints](../002-openai-providers/SPEC-002.md).

## Closure decision

After his test of GraniteTranslate with `granite4:3b`, Olivier confirmed in the chat: "The test works well, lot 001 can be closed". This acceptance applies to the candidate identified above. The closure is ordinary and total according to SAW 3.2 §7.

## Historical convergences

First convergence of the lot.
