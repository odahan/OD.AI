# LOT-018 — Transcription and text-to-speech

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## Objective

Provide two common audio operations with the same acquisition mechanisms as the chat.

## Context

D-006 records this capability in the initial core. The [consolidated specification](../../Docs/OD.AI-Specification-v0.2.md) fixes the common contracts.

## In scope

Provide two common audio operations with the same acquisition mechanisms as the chat. Qualification uses consumers dedicated to OD.AI.

## Out of scope

Music, sound effects, and real-time audio conversation.

## Requirements

### REQ-018-001 — Access and contract

Expose the transcription of audio content to text and the synthesis of text to audio. Use the corresponding .NET interfaces when their contract is retained for the distributed version. Qualify at least one provider per operation.

### REQ-018-002 — Results and limits

Document the supported formats, available language and voice options, stream lifecycle management, cancellation, and limits per provider.

## Important cases

Invalid audio input, unsupported format, unavailable voice, cancellation during an exchange.

## Dependencies

LOT-002 for the integration reference. Execute this lot after LOT-017 according to D-006.

## Known constraints

Apply the project rules, notably R-008. Identify the targets, versions, and evaluated evidence.
