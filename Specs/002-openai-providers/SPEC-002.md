# LOT-002 — OpenAI API and compatible endpoints

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Objective

Provide two explicit access modes to the OpenAI chat, with an acquisition and observability compliant with the core.

## Context

[Consolidated Specification](../../Docs/OD.AI-Specification-v0.2.md), [inventory](../../../OD.AI-SAW-archive-2026-11-25/Docs/ExistingImplementations.md), [gaps](../../../OD.AI-SAW-archive-2026-11-25/Docs/GapAnalysis.md), and [approved use cases](../../Docs/UsageScenarios.md). Applicable references in these documents: TA-02, MLA-01, EC-03, EC-04, and EC-06. UC-01, UC-02, and UC-06.

## In scope

- Standard OpenAI API with explicit credential.
- Compatible with provided base URL, without authentication or with credential depending on the connection.
- Reachability verification, discovery when available, explicit model, and chat.

## Out of scope

Sign in with ChatGPT, embeddings, specialized media, WPF, host migration and universal support for compatible servers.

## Requirements

### REQ-002-001 — Selection and isolation of modes

Save standard and compatible modes independently. Require an explicit credential for the official route. On the compatible route, anonymous mode does not emit an authentication header and authenticated mode only resolves the connection reference. Refuse the absence of required credentials and the use of one session per account on these paths.

### REQ-002-002 — Origin validation and transport

Validate schema, origin, base path, and network restrictions before sending. Authorize HTTPS with certificate verification for authenticated remote connections. Apply the loopback policy and explicit host agreement for private HTTP without secret. Block redirects likely to change the effective destination. Any same-origin redirect authorization must maintain origin and path validation. No implicit fallback.

### REQ-002-003 — Catalog, model, and capabilities

Expose reachability and discovery separately. Distinguish between empty list, missing discovery, and failure. Authorize an explicit model without imposing the catalog. Render known, incompatible, or unknown capabilities with their provenance. Define recognized chat options for verified routes, their priority, and the handling of inapplicable values.

### REQ-002-004 — Standard chat and diagnostics

Expose complete response and stream by IChatClient. Respect cancellation, deadlines, request isolation, stop without retry after stream start, and core events. Distinguish access denied, missing model, quota, timeout, and invalid protocol. Ordinary events and exceptions contain neither secret nor raw body.

## Important cases

- A model is manually entered on an endpoint without a catalog.
- A compatible URL contains a base path, and a redirect attempts to change origin.
- The quota is reached after the first fragments.

## Dependencies

[LOT-001](../001-core-ollama/SPEC-001.md). Leverage validated results from dependent lots.

OpenAI SDK and Microsoft.Extensions.AI adaptation compatible with LOT-001. Freeze resolved versions and name proven servers and operations.

## Known constraints

Apply R-001 to R-007 according to scope. Default contract proofs use dummy servers. Support for an additional access mode requires an identified contract and a scope decision.
