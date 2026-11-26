# LOT-015 — Volatile statistics per session

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Objective

Consult the activity and usage of a chat client during its lifetime.

## Context

D-006 registers this capability in the initial core. The [consolidated specification](../../Docs/OD.AI-Specification-v0.2.md) sets the common contracts.

## In scope

Consult the activity and usage of a chat client during its lifetime. The qualification uses consumers dedicated to OD.AI.

## Out of scope

Extend statistics to all other operation families and calculate billing.

## Requirements

### REQ-015-001 — Access and contract

Associate each acquired `IChatClient` with a snapshot viewable via `GetService<T>()`. Keep it in memory during the client's lifetime, without depending on event subscription. Guarantee isolation between clients and consistency during concurrent calls.

### REQ-015-002 — Results and limits

Count completed, failed, and canceled calls. Measure the cumulative duration and the delay until the first visible text in streaming. Accumulate the input and output tokens declared by the provider with their coverage by measurement. Count each call only once and identify missing or partial data.

## Important cases

Two clients on the same profile, overlapping calls, partial or interrupted streams, missing counters, and repeated usage blocks.

## Dependencies

LOT-001, LOT-002, LOT-005, and LOT-014. D-006 sets the priority.

## Known constraints

Apply the project rules, notably R-008. Identify targets, versions, and evaluated evidence.
