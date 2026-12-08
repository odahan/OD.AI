# Project

## Purpose

OD.AI provides .NET applications with unified access to common AI services, with an optional WPF interface for settings.

## Problem

Applications reproduce client creation, provider integration, settings, discovery, secrets, and diagnostics. The cost of this duplication increases when provider protocols or capabilities evolve.

## Users and actors

- A .NET utility developer can create a client from an immediate target.
- A Windows host developer can compose settings with the optional WPF layer.
- An advanced host developer can pass a client to MAF or acquire an embeddings generator.
- Library managers qualify these uses with test programs dedicated to the project.

## Scope

The first release covers chat, embeddings, session statistics, guided decisions, reranking, transcription, text-to-speech, image generation, structured outputs, multimodal inputs, and tool calls. Its scope includes target selection, inference provider abstraction, options and capabilities, discovery, client acquisition, diagnostics, profiles and credentials, optional local administration, and a WPF settings interface. Under SAW, the project forms a self-contained set of documents.

## Out of scope

Agent and workflow orchestration, business tools and prompts, RAG and vector storage, business routing between destinations, automatic installation or global steering of engines, conversational history, resident service, and library adoption in existing applications. Image editing, music, sound effects, and real-time audio are subsequent extensions.

## Stable functional characteristics

The product must remain simple to integrate, asynchronous for its operations, usable with anonymous targets, and compatible with standard .NET inference APIs. The host controls the destination, persistence, content, and logging. The per-account provider is optional, and the application retains its own identity and secrets.

## Glossary

| Term | Meaning |
| --- | --- |
| Provider | Adapter of a protocol and an access mode. |
| Target | Provider, destination, model, and applicable options. |
| Profile | Explicit reference to a reusable target. |
| Client | Inference object usable by the application and released after its request or execution. |
| MAF | Microsoft Agent Framework, used by some hosts. |
| Residence | Presence of a model in the engine's memory. |

The [historical v0.2 design baseline](Docs/OD.AI-Specification-v0.2.md) records the project's initial direction. See the [developer guide](Docs/DeveloperGuide.html) for the released API and the [project status](STATUS.md) for current work and release records.
