# LOT-014 — Sign in with ChatGPT Provider

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Objective

Qualify the OD.AI account provider independently of any existing application.

## Context

The [consolidated specification](../../Docs/OD.AI-Specification-v0.2.md), the [use cases](../../Docs/UsageScenarios.md) and D-005 define the context.

## In scope

- Refuse account operations when the host is ineligible or has not registered the provider. Keep profiles and other access paths.
- Separate explicit connection from client acquisition. Qualify the callback, status, PKCE, signed identity, consent, rotation and logout with host and account isolated vaults.
- Qualify the catalog, model selection and Responses up to the terminal result. Distinguish refusals and interruptions and purge diagnostics.
- Exercise the account cycle in an OD.AI test program. Any potential real test uses the identity of this program and an authorized account in a distinct framework.

## Out of scope

Modification and validation of existing applications.

## Requirements

### REQ-014-001

Refuse account operations when the host is ineligible or has not registered the provider. Retain profiles and other access paths.

### REQ-014-002

Separate explicit connection from client acquisition. Qualify callback, state, PKCE, signed identity, consent, rotation, and logout with vaults isolated by host and account.

### REQ-014-003

Qualify the catalog, model selection, and Responses up to the terminal result. Distinguish refusals and interruptions and purge diagnostics.

### REQ-014-004

Execute the account cycle in an OD.AI test program. Any potential real test uses the identity of this program and an authorized account in a distinct framework.

## Important cases

- Execute the eligibility matrix and observe the absence of access to the browser, network, and vault when access is disabled.
- Test the protocol and rotation with controlled server, browser, and vault.
- Test model selection, refusal, incomplete flows, and diagnostics with fixtures.
- Publish and execute an identifiable OD.AI consumer. Record the framework, evidence, and verdict of the required path.

## Dependencies

LOT-002 and LOT-003. Examine the generic code from the old LOT-004 as a technical base without adopting its verdict.

## Known constraints

Apply R-001 to R-008 according to the scope. Identify the evaluated program and candidate.
