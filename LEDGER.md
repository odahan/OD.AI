# Ledger

Previous validations were received on November 24, 2026. The time applied to entries is that of their recording in OD.AI.

## D-001 — Pre-specification and method reference

Date: 2026-11-24T23:35:41  
Decided by: Olivier (owner of OD.AI)  
Decision: Validate pre-specification v0.1 and apply SAW 3.2 according to the executable specification kept in Docs.  
Reason: Establish the scope of OD.AI and the management method from a common source.  
Source: [Pre-specification v0.1](../OD.AI-SAW-archive-2026-11-25/Docs/OD.AI%20-%20Preliminary%20Specification%20v0.1.md), owner confirmation.  
Consequences: Copy the normative reference to the root during initialization.

## [OBSOLETE 2026-11-25] D-002 — Approved cross-functional audit

Replaced by: D-005

Date: 2026-11-24T23:35:41  
Decided by: Olivier (owner of OD.AI)  
Decision: Validate the four audit deliverables.  
Reason: Existing sources, capabilities, and uncertainties constitute the basis of OD.AI contracts and the proposed order of work.  
Source: [Inventory](../OD.AI-SAW-archive-2026-11-25/Docs/ExistingImplementations.md), [matrix](../OD.AI-SAW-archive-2026-11-25/Docs/FeatureMatrix.md), [gaps](../OD.AI-SAW-archive-2026-11-25/Docs/GapAnalysis.md), [strategy](../OD.AI-SAW-archive-2026-11-25/Docs/ExtractionStrategy.md), owner confirmation.  
Consequences: Report usage decisions and remaining verifications in the consolidation.

## D-003 — Usage contract and asynchronous execution

Date: 2026-11-24T23:35:41  
Decided by: Olivier (owner of OD.AI)  
Decision: Validate usage scenarios. Require a direct IChatClient created in one instruction, anonymous or reusable configurations with explicit persistence, a short lifetime, asynchronous operations outside the main thread, and an optional logging mechanism independent of the host.  
Reason: Allow utilities and WPF or MAF hosts to integrate the library without imposed infrastructure and without blocking their interface.  
Source: [Approved use cases](Docs/UsageScenarios.md), explicit requirements, and owner validation.  
Consequences: Illustrative signatures and modalities still presented as proposals are specified in the lot specifications. Candidate criteria serve to define applicable gates.

## D-004 — Access by host-declared account

Date: 2026-11-24T23:35:41  
Decided by: Olivier (owner of OD.AI)  
Decision: Retain the declaration of open source character by application. The negative declaration disables the Sign in with ChatGPT mode. Current AI applications are declared open source and eligible by the owner.  
Reason: Allow the same package to be integrated into applications with differing access conditions.  
Source: [Gaps EC-02 and EC-10](../OD.AI-SAW-archive-2026-11-25/Docs/GapAnalysis.md), [UC-07](Docs/UsageScenarios.md#uc-07--sign-in-with-chatgpt-at-hosts-discretion), owner instructions.  
Consequences: Verify during the concerned lot the deactivation in the core and the effective authorizations of each published path.

## D-005 — Develop and qualify OD.AI in a standalone project

Date: 2026-11-25T21:47:33  
Decided by: Olivier (owner of OD.AI)  
Decision: Restore TextAid sources and production executable to V136. Reserve the present project for the development, qualification, and preparation of the NuGet distribution of OD.AI and OD.AI.Wpf. Evolutions of existing applications fall under their respective projects. Perform OD.AI tests with dedicated programs from this project and remove copies of applications as well as their artifacts.  
Reason: Prevent the library's refinement from modifying production applications or making their validation indispensable.  
Source: Olivier's instructions from November 25, 2026, on the restoration of TextAid and the refocusing of OD.AI.  
Consequences: OD.AI results for closed lots remain historical. LOT-004 is replaced by LOT-014, which resumes account authentication with a dedicated test host. Planned lots 005, 006, and 009 are refocused on the library and its test consumers. Adoption lots 010 to 013 are canceled in OD.AI. Provider lots 007 and 008 retain their technical objective. Design resumption awaits a new instruction.  
Replaces: D-002 for the implementation trajectory.

## D-006 — Common capabilities of the first distribution

Date: 2026-11-25T23:37:44  
Decided by: Olivier (owner of OD.AI)  
Decision: Extend the initial core to volatile statistics per session, decision with Jev, reranking, transcription and text-to-speech, image generation, then to structured, multimodal chat and tool calls. Process these additions in this order. Defer specialized capabilities to future extensions.  
Reason: Give applications unified access to common use cases and prevent them from rebuilding these integrations.  
Source: Approval of the order and initial scope by Olivier in the OD.AI conversation.  
Consequences: Plan LOT-015 to LOT-020. LOT-009 qualifies the entire core before the first distribution. Administration 007 and 008 follows its trajectory and D-005 continues to apply to all lots.

## D-007 — Native Claude Connector

Date: 2026-11-26T00:06:45  
Decided by: Olivier (owner of OD.AI)  
Decision: Provide for a distinct Claude connector, via the Anthropic Messages API.  
Reason: Give consumers explicit access to Claude and qualify native chat contracts on supported models.  
Source: Request "Provide for a Claude connector then" after reviewing the OpenAI compatible layer.  
Consequences: Plan LOT-021 after LOT-020 and integrate its qualification into LOT-009. The order of lots defined by D-006 is maintained.

## D-008 — Separate the GitHub overview from the S.A.W. bootstrap

Date: 2026-11-26T23:38:23  
Decided by: Olivier (owner of OD.AI)  
Decision: Use the root README.md as the public GitHub overview and move the OD.AI working protocol to SAW-BOOTSTRAP.md.  
Reason: Give visitors an introduction to the library and its runnable examples while keeping the project workflow accessible.  
Source: Owner instruction to rename the existing bootstrap and create a project README for GitHub.  
Consequences: In OD.AI, references in the S.A.W. executable specification to the project working protocol in README.md resolve to SAW-BOOTSTRAP.md. The public README links to it, and lot artifacts link to it directly. The normative reference and all lot requirements, verdicts, and states retain their existing content.

## D-009 — Prepare the 1.0.0 release

Date: 2026-11-26T23:51:40  
Decided by: Olivier Dahan  
Decision: Close LOT-022 on its total convergence and start qualification of OD.AI and OD.AI.Wpf 1.0.0. Include an English-first bilingual developer guide and permit noncommercial use free of charge. Commercial use requires prior written permission from the author.  
Reason: Establish a public API reference and verify the release packages before distribution.  
Source: Owner instructions for the 1.0.0 release.  
Consequences: LOT-023 prepares and qualifies the release. Host eligibility for Sign in with ChatGPT continues to follow D-004 and the applicable provider terms.
