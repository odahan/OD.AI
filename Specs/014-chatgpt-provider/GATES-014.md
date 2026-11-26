# Gates — LOT-014

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## G-014-001 — Composition and preliminary refusal

Type: AUTO  
Status: PASS  
Defined at: 2026-11-25T21:47:33  
Condition: REQ-014-001.  
Method: Execute the eligibility matrix and observe the absence of access to the browser, network, and vault when access is disabled.  
Tested at: 2026-11-25T22:08:07  
Evaluated result: OD.AI and OD.AI.Wpf 0.4.0-preview.2, [identified candidate](CANDIDATE-014.md).  
Result: PASS.  
Evidence: Eligibility and registration matrix, no associated opening or request, and no vault access in disabled mode. The suite verifies the retention of profiles and previous paths. [Test log](../../artifacts/lot-014/test.txt) · [Probe](../../artifacts/lot-014/probe.txt).

## G-014-002 — OAuth and isolated sessions

Type: AUTO  
Status: PASS  
Defined at: 2026-11-25T21:47:33  
Condition: REQ-014-002.  
Method: Test the protocol and rotation with controlled server, browser, and vault.  
Tested at: 2026-11-25T22:08:07  
Evaluated result: OD.AI 0.4.0-preview.2, [identified candidate](CANDIDATE-014.md).  
Result: PASS.  
Evidence: Local callback, PKCE, synthetic signed identity, absent consent, cancellation, isolation, rotation with contention between vaults, read failure, and revocation are exercised by the doubles. [Test log](../../artifacts/lot-014/test.txt).

## G-014-003 — Catalog and terminal result

Type: AUTO  
Status: PASS  
Defined at: 2026-11-25T21:47:33  
Condition: REQ-014-003.  
Method: Test model selection, refusal, incomplete flows, and diagnostics with fixtures.  
Tested at: 2026-11-25T22:08:07  
Evaluated result: OD.AI 0.4.0-preview.2, [identified candidate](CANDIDATE-014.md).  
Result: PASS.  
Evidence: Catalog and account labels, model control, refusal, incomplete flow without retry, terminal result, and purged diagnostics. [Test log](../../artifacts/lot-014/test.txt).

## G-014-004 — Qualification of the dedicated program

Type: AUTO  
Status: PASS  
Defined at: 2026-11-25T21:47:33  
Condition: REQ-014-004.  
Method: Publish and run an identifiable OD.AI consumer. Record the framework, evidence, and verdict of the required path.  
Tested at: 2026-11-25T22:08:07  
Evaluated result: OD.AI Account Qualification Program, [program and package manifest](../../artifacts/lot-014/manifest-sha256.txt).  
Result: PASS.  
Evidence: The published Windows executable passes the six scenarios. It uses the same OD.AI assembly as the NuGet. The synthetic path covers explicit connection, renewal, catalog, inference, and logout. [Probe Log](../../artifacts/lot-014/probe.txt).
