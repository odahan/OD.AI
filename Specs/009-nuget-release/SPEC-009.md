# LOT-009 — Qualification and NuGet distribution

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Objective

Prepare a versioned and reproducible delivery of OD.AI and OD.AI.Wpf on a test feed.

## Context

The [consolidated specification](../../Docs/OD.AI-Specification-v0.2.md), the [use cases](../../Docs/UsageScenarios.md), and decisions D-005, D-006, and D-007 define the context.

## In scope

- Define the delivered scope, versions and dependency ranges, schema compatibility, and provider limitations.
- Create the packages in an isolated feed and produce versions, identities, and fingerprints. Install and run a CLI consumer and a WPF consumer dedicated to OD.AI. Verify the dependency graph and client acquisition.
- Verify the coverage of the initial core in the packages with dedicated consumers.
- Verify clean installation, upgrade, and rollback to the previous version if available, with synthetic profiles and a results log.
- Associate release notes, provenance, and instructions with the candidate. Obtain a separate authorization before public release and then verify the retrieved packages.

## Out of scope

Modification and validation of existing applications.

## Requirements

### REQ-009-001

Define the delivered scope, versions and dependency ranges, schema compatibility, and provider limitations.

### REQ-009-002

Create the packages in an isolated feed and produce versions, identities, and fingerprints. Install and run a CLI consumer and a WPF consumer dedicated to OD.AI. Verify the dependency graph and client acquisition.

### REQ-009-003

Verify clean installation, upgrade, and rollback to the previous version if available, with synthetic profiles and a results log.

### REQ-009-004

Associate release notes, provenance, and instructions with the candidate. Obtain a separate authorization before public release and then verify the retrieved packages.

### REQ-009-005 — First distribution core

Qualify from the packages the statistics consultation, the Jev/System One decision, reranking, transcription, text-to-speech, image generation, structured outputs, multimodal inputs, and tool calls. Record for each capability a dedicated path, the verified targets, and their limits. Include the capability matrix and examples in the delivery documentation.

Execute from the packages the native Claude path of LOT-021 and attach the connector's evidence and limits to the distribution candidate.

## Important cases

- Install the test feed into clean consumers and verify identity, graph, and execution.
- Verify the installed versions and the preservation of fixtures between installation, upgrade, and restoration.
- Record the nominal acceptance of the scope and version. Any external distribution follows its separate decision.

## Dependencies

LOT-003, LOT-014, LOT-005, LOT-006, and LOT-015 to LOT-021 for the first distribution core. LOT-007 and LOT-008 if their capabilities are included in the candidate.

## Known constraints

Apply R-001 to R-008 according to the scope. Identify the program and the evaluated candidate.
