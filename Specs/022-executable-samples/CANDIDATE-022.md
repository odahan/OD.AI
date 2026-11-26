# Local candidate — LOT-022

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

The [catalog](../../samples/README.md) contains 58 new focused projects, including seven WPF, and the two existing applications. The projects belong to the solution and reference the current OD.AI or OD.AI.Wpf sources. Documentation snippets point to the compiled files. The [SHA-256 manifest](../../artifacts/lot-022/manifest-sha256.txt) identifies 191 sources and proofs.

| Verification | Result |
| --- | --- |
| [Release Compilation](../../artifacts/lot-022/build.txt) | 60 catalog projects compiled, zero errors and zero warnings. |
| [Index and links](../../artifacts/lot-022/links.txt) | 204 valid local links in 59 guides, including index. |
| [Standalone verifications](../../artifacts/lot-022/smoke.txt) | 17 successful cases. Validation, cancellation, diagnostics, capacity, temporary profile cycle, and explicit option check of the six mutant commands. |
| [Chat on LM Studio](../../artifacts/lot-022/live-chat.txt) | Connection, catalog, and `PONG` response with Qwen3.5-35B-A3B. |
| [Native API Reading](../../artifacts/lot-022/live-administration.txt) | Inventory and job tracking on LM Studio 0.4.29+2. Inspection of the installed and non-resident model on Ollama 0.40.18. |
| [Embeddings](../../artifacts/lot-022/embedding-fixture.txt) | Model and text verified on a temporary compatible HTTP route. Three-value vector received. |
| [WPF Opening](../../artifacts/lot-022/wpf-launch.txt) | The embedded editor and the provider selection window start and then close normally. |
| [.NET Regression](../../artifacts/lot-022/test.txt) | 219 OD.AI tests and five OD.AI.Wpf tests passed. |

Cloud calls and authentication exchanges are covered by the project fixtures. Their guides indicate the accesses and files required for real tests. Admin writes were tested by CLI refusal and by fixtures, with real read tests in this lot. The [Verify.ps1 script](../../samples/Verify.ps1) replays the compilation and standalone verifications.
