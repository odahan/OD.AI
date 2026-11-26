# LOT-021 — Native Claude connector

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Objective

Expose Claude as a distinct provider in OD.AI via the Anthropic Messages API.

## Context

D-007 adds the native connector to the core. LOT-020 defines the common advanced chat contracts.

## In scope

Direct access to the Anthropic API via a key provided by the host, model discovery, full and streaming chat, integration of advanced chat capabilities qualified by model. Profiles and diagnostics follow OD.AI contracts.

## Out of scope

Access via user subscription, third-party platforms, tool execution by OD.AI and Claude-specific features without a common contract.

## Requirements

### REQ-021-001 — Target and chat

Define a native Claude target with an official destination and explicit API version. Reuse target resolution, profiles, key resolver, and diagnostics. Expose the catalog, full chat, and stream via OD.AI contracts. Preserve the chosen model and make a refusal, a delay, a cancellation, and an incomplete stream observable.

### REQ-021-002 — Capabilities by model

Qualify via LOT-020 contracts the structured outputs, multimodal inputs, and tool calls on compatible Claude models. Record the models, options, and proven formats. The host remains responsible for the execution of its tools.

## Important cases

Paginated catalog, profile and direct target, unavailable key, interrupted stream after a fragment, provider refusal, model without the requested capability, tool call followed by a host result.

## Dependencies

LOT-002, LOT-005 and LOT-020. Execute after LOT-020, before the first distribution qualification in LOT-009.

## Known constraints

Apply project rules, specifically R-003, R-004 and R-008. Identify the API version, the models, and the evaluated candidate.
