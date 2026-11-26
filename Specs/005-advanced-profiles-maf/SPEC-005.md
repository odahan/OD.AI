# LOT-005 — Advanced Profiles and MAF Interoperability

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Objective

Qualify the profiles and the lifecycle of OD.AI clients with a dedicated MAF test program.

## Context

The [consolidated specification](../../Docs/OD.AI-Specification-v0.2.md), the [use cases](../../Docs/UsageScenarios.md) and D-005 define the context.

## In scope

- Associate explicit aliases and profiles with multiple connections. Preserve the acquired target during a profile change and signal missing or invalid profiles.
- Execute a complete call and a flow via a `ChatClientAgent` in a dedicated consumer. Verify the targeted MAF version and the supported, unavailable, or unknown capabilities.
- Prove client ownership, cancellation, early termination, concurrency, and transport release without implicit retry.
- Qualify target selection, error states, and diagnostics with a test WPF consumer when the interface is concerned.

## Out of scope

Modification and validation of existing applications.

## Requirements

### REQ-005-001

Associate explicit aliases and profiles with multiple connections. Preserve the acquired target during a profile change and signal missing or invalid profiles.

### REQ-005-002

Execute a complete call and a flow via a `ChatClientAgent` in a dedicated consumer. Verify the targeted MAF version and the supported, unavailable, or unknown capabilities.

### REQ-005-003

Prove client ownership, cancellation, early termination, concurrency, and transport release without implicit retry.

### REQ-005-004

Qualify target selection, error states, and diagnostics with a test WPF consumer when the interface is concerned.

## Important cases

- Synthetic fixtures of connections, aliases, invalid profiles, and configuration snapshots.
- Execute the MAF consumer with duplicates, cancellation, concurrency, and flow stop.
- Test profile selection, error state, and diagnostics with a dedicated program.

## Dependencies

LOT-001, LOT-002 and LOT-003.

## Known constraints

Apply R-001 to R-008 according to the scope. Identify the program and the evaluated candidate.
