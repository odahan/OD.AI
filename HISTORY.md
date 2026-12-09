# History

## 2026-11-24T23:36:13 — Documentation initialization and LOT-001 planning

Actor: Codex  
Operation: Applied  
References: D-001 to D-004, R-001 to R-007, LOT-001, F-001-001 to F-001-003, G-001-001 to G-001-006.  
Summary: Existing validations recorded, consolidated specification v0.2 prepared, bootstrap created and SAW 3.2 reference copied identically. The first lot was recorded as Planned after definition and verification of its requirements and gates. Audit texts and approved scenarios remain preserved in Docs.

## 2026-11-24T23:47:42 — Specification and planning of LOT-002 to LOT-013

Actor: Codex  
Operation: Preparation of specifications, findings, and gates, then recording of lots as Planned.  
References: LOT-001 to LOT-013. LOT-001 was already planned.  
Documents: Specs/, Docs/OD.AI-Specification-v0.2.md, STATUS.md.  
Outcome: Applied  
Summary: Detailed trajectory at the owner's request. Distribution, Ollama administration, LM Studio qualification, and application adoption lots have their own proofs. Links, identifiers, and requirement attachments to gates were verified before the STATUS change. The execution slot remains free.

## 2026-11-24T23:54:24 — Start of LOT-001

Actor: Codex  
Operation: Planned → In-progress.  
References: LOT-001, STATUS.md.  
Outcome: Applied  
Summary: Olivier explicitly authorized the start in the chat. Bootstrap read and slot verified before transition.

## 2026-11-25T00:09:20 — Candidate LOT-001 and automatic evaluations

Actor: Codex  
Operation: Core realization, local package fabrication, evaluation of G-001-001 to G-001-005, and processing of findings.  
References: LOT-001, F-001-002 to F-001-004, G-001-001 to G-001-006.  
Documents: Specs/001-core-ollama/CANDIDATE-001.md, GATES-001.md and FINDINGS-001.md, STATUS.md.  
Outcome: Applied  
Summary: OD.AI 0.1.0-preview.1, SHA-256 B9CF5194D62153669E3C9998F652858DC757C6318E0A707064AEC610FBFBA653. Twenty-two tests and the installation probe succeed. LOT-001 remains In-progress pending human verdict G-001-006.

## 2026-11-25T00:19:32 — Ollama translation demonstration for LOT-001

Actor: Codex  
Operation: Local publication of GraniteTranslate.exe, independent consumer of the identified package.  
References: LOT-001, G-001-006.  
Documents: Specs/001-core-ollama/CANDIDATE-001.md, STATUS.md, samples/GraniteTranslate/.  
Outcome: Applied  
Summary: The standalone Windows x64 CLI is located next to the NuGet. The input scenarios and the Ollama granite4:3b contract were verified on a simulated server. G-001-006 remains a human validation.

## 2026-11-25T00:25:29 — Human validation and closure of LOT-001

Actor: Codex  
Operation: Recording of human verdict G-001-006, transitions In-progress → Ready-to-close → Closed, TOTAL convergence.  
References: LOT-001, G-001-006, CONVERGENCE-001.  
Documents: Specs/001-core-ollama/GATES-001.md, Specs/001-core-ollama/CONVERGENCE-001.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier accepts candidate OD.AI 0.1.0-preview.1 after his GraniteTranslate test. The six gates and the layout of the four findings were verified. The slot is free.

## 2026-11-25T00:30:16 — Start of LOT-002

Actor: Codex  
Operation: Planned → In-progress.  
References: LOT-002, LOT-001, STATUS.md.  
Outcome: Applied  
Summary: Olivier authorized the start in the chat. Bootstrap read, LOT-001 closed and slot verified.

## 2026-11-25T00:43:05 — LOT-002 Candidate and automatic proofs

Actor: Codex  
Operation: Completion of the two OpenAI modes, manufacturing and evaluation of the local package.  
References: LOT-002, F-002-001, F-002-002, G-002-001 to G-002-004.  
Documents: Specs/002-openai-providers/CANDIDATE-002.md, FINDINGS-002.md, GATES-002.md, STATUS.md.  
Outcome: Applied  
Summary: OD.AI 0.2.0-preview.1, SHA-256 1E8216E86F3D30829793E7D3A575BA313200399FD7AD6C0E4EB1711476BFFD36. The 46 tests and the installed NuGet probe succeed. The automatic gates are PASS. LOT-002 remains In-progress pending human verdict G-002-004.

## 2026-11-25T00:48:42 — Human validation and closure of LOT-002

Actor: Codex  
Operation: Recording of human verdict G-002-004, transitions In-progress → Ready-to-close → Closed, TOTAL convergence.  
References: LOT-002, G-002-004, CONVERGENCE-002.  
Documents: Specs/002-openai-providers/GATES-002.md, Specs/002-openai-providers/CONVERGENCE-002.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier validates candidate OD.AI 0.2.0-preview.1. The four gates and the layout of the two findings were verified. The slot is free.

## 2026-11-25T00:49:59 — Start of LOT-003

Actor: Codex  
Operation: Planned → In-progress.  
References: LOT-003, LOT-001, LOT-002, STATUS.md.  
Outcome: Applied  
Summary: Start authorized by Olivier in the chat. The two dependencies are closed. Clean TextAid reference recorded before modification: 7ea32eb5979823d0329450b3b91fbd09567ca832.

## 2026-11-25T01:09:04 — LOT-003 Local Candidate

Actor: Codex  
Operation: Local delivery of OD.AI and OD.AI.Wpf 0.3.0-preview.1 NuGets and the TextAid Windows x64 candidate.  
References: LOT-003, F-003-001, G-003-001 to G-003-004.  
Documents: Specs/003-profiles-wpf-textaid/CANDIDATE-003.md, FINDINGS-003.md, GATES-003.md, STATUS.md.  
Outcome: Applied  
Summary: 54 core tests and two WPF tests succeed. The probes of the two packages and the dummy TextAid flows succeed. The candidate is published next to the previous installation. LOT-003 remains In-progress to verify the start, the rollback, and collect the human verdict.

## 2026-11-25T04:49:30 — Preparatory verification of G-003-003

Actor: Codex  
Operation: Verification of binary fingerprints and test conditions on the Windows desktop.  
References: LOT-003, G-003-003.  
Documents: Specs/003-profiles-wpf-textaid/CANDIDATE-003.md, STATUS.md.  
Outcome: Applied  
Summary: The four fingerprints match the manifest. The Windows shell refuses access from the Codex session. Logging of the recovery procedure on an isolated Windows test desktop. G-003-003 remains TO TEST.

## 2026-11-25T05:31:43 — Start and rollback of TextAid in Windows Sandbox

Actor: Codex  
Operation: Logging of the test reported by Olivier and evaluation of G-003-003.  
References: LOT-003, G-003-003, G-003-004.  
Documents: Specs/003-profiles-wpf-textaid/CANDIDATE-003.md, Specs/003-profiles-wpf-textaid/GATES-003.md, STATUS.md.  
Outcome: Applied  
Summary: The two executables start and their settings open in Windows Sandbox. G-003-003 passes to PASS with the dummy test results and the already verified fingerprints. The connection to the Ollama engine and the human validation G-003-004 remain to be performed.

## 2026-11-25T05:43:32 — Human test of the networked Ollama path

Actor: Codex  
Operation: Logging of the test reported by Olivier in Windows Sandbox.  
References: LOT-003, G-003-004.  
Documents: Specs/003-profiles-wpf-textaid/GATES-003.md, STATUS.md.  
Outcome: Applied  
Summary: The Ollama network catalog is loading. The selection and saving of a model followed by a French to English translation triggered by the shortcut are successful. G-003-004 remains TO TEST for other paths and accessibility.

## 2026-11-25T06:00:40 — Human tests of TextAid on the Windows workstation

Actor: Codex  
Operation: Recording of local tests reported by Olivier.  
References: LOT-003, G-003-004.  
Documents: Specs/003-profiles-wpf-textaid/GATES-003.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier confirms the local Ollama and OpenAI compatible paths as well as the keyboard, focus, and readability. Verification of path maintenance by existing account and the human verdict remain to be obtained.

## 2026-11-25T06:15:19 — Correction of OpenAI cancellation and republication of TextAid

Actor: Codex  
Operation: Update of TextAid sources and the driver, addition of a cancellation test, and republication of the candidate.  
References: LOT-003, F-003-002, G-003-003, G-003-004.  
Documents: Specs/003-profiles-wpf-textaid/CANDIDATE-003.md, Specs/003-profiles-wpf-textaid/FINDINGS-003.md, Specs/003-profiles-wpf-textaid/GATES-003.md, STATUS.md.  
Outcome: Applied  
Summary: The cancellation command is visible at the bottom of the settings and accessible via Esc. The 254 tests pass. The initial candidate is archived and the manifest fingerprints have been verified. The startup of the republished binary and the cancellation in the interface remain to be confirmed.

## 2026-11-25T06:21:14 — Confirmation of OpenAI cancellation

Actor: Codex  
Operation: Recording of the result reported by Olivier on the corrected candidate.  
References: LOT-003, F-003-002, G-003-003, G-003-004.  
Documents: Specs/003-profiles-wpf-textaid/GATES-003.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier confirms that the cancellation works. He reports the disappearance of the progress bar without specifying at what point. The TextAid reference executable still possesses its undo fingerprint.

## 2026-11-25T06:27:00 — Progress bar in the fixed footer of the settings

Actor: Codex  
Operation: Correction of the display in the TextAid project and the driver, rendering test, and republication of the candidate.  
References: LOT-003, F-003-003, G-003-003, G-003-004.  
Documents: Specs/003-profiles-wpf-textaid/CANDIDATE-003.md, Specs/003-profiles-wpf-textaid/FINDINGS-003.md, Specs/003-profiles-wpf-textaid/GATES-003.md, STATUS.md.  
Outcome: Applied  
Summary: The progress bar is visible in the fixed footer during an OpenAI operation and disappears at the end. The WPF rendering was verified at rest, during waiting, and after tab change. The 254 tests of the TextAid project pass. The previous candidate is archived. The reference executable retains its fingerprint.

## 2026-11-25T06:33:02 — LOT-003 ready to close

Actor: Codex  
Operation: Recording of human validation, startup and undo test, preparation of total convergence, and Ready-to-close transition.  
References: LOT-003, G-003-003, G-003-004.  
Documents: Specs/003-profiles-wpf-textaid/GATES-003.md, Specs/003-profiles-wpf-textaid/CONVERGENCE-003.md, STATUS.md.  
Outcome: Applied  
Summary: The four gates are PASS. The candidate and the previous version started in the same offline Sandbox. The test configuration fingerprint is identical after the undo. The proposed total convergence awaits closure acceptance.

## 2026-11-25T06:37:01 — Closure of LOT-003

Actor: Codex  
Operation: Recording of Olivier's acceptance and Ready-to-close → Closed transition.  
References: LOT-003, CONVERGENCE-003, G-003-001 to G-003-004.  
Documents: Specs/003-profiles-wpf-textaid/CONVERGENCE-003.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier accepted the presented total convergence. The four gates are PASS and the three findings are resolved locally. The slot is free for LOT-004.

## 2026-11-25T21:08:18 — Start of LOT-004

Actor: Codex  
Operation: Planned → In-progress transition at Olivier's request.  
References: LOT-004, LOT-002, LOT-003.  
Documents: STATUS.md, Specs/004-chatgpt-sign-in/SPEC-004.md, Specs/004-chatgpt-sign-in/FINDINGS-004.md, Specs/004-chatgpt-sign-in/GATES-004.md.  
Outcome: Applied  
Summary: The two dependent lots are closed and LOT-004 occupies the active slot. The TextAid candidate from LOT-003 serves as a reference. The first action concerns the official access contract and the preparation of the real TextAid test.

## 2026-11-25T21:29:02 — Account provider extraction and TextAid candidate

Actor: Codex  
Operation: Extraction of the TextAid sequence to OD.AI, connection of TextAid, creation of packets, and local publication of the Windows candidate.  
References: LOT-004, F-004-001, F-004-002, G-004-001 to G-004-004.  
Documents: Specs/004-chatgpt-sign-in/CANDIDATE-004.md, Specs/004-chatgpt-sign-in/FINDINGS-004.md, Specs/004-chatgpt-sign-in/GATES-004.md, STATUS.md.  
Outcome: Applied  
Summary: The three AUTO gates are PASS. The resumption of the protected TextAid file is verified with a DPAPI fixture and the Windows publication is identified by fingerprint. The actual test of the candidate remains to be validated by a person with an authorized account.

## 2026-11-25T21:53:20 — Restoration of TextAid V136 and refocusing of OD.AI

Actor: Codex  
Operation: Restoration of TextAid sources to V136, recompilation and local replacement of the production executable, cleaning of OD.AI application copies and artifacts, update of the scope and lots.  
References: D-005, R-008, LOT-004, LOT-005, LOT-006, LOT-009, LOT-010 to LOT-014.  
Documents: PROJECT.md, RULES.md, LEDGER.md, STATUS.md, Docs/OD.AI-Specification-v0.2.md and specifications of the concerned lots.  
Outcome: Applied  
Summary: TextAid returned to V136 (`7ea32eb5979823d0329450b3b91fbd09567ca832`) with a clean Git tree. The recompiled production binary has the SHA-256 `7E1A31F40B7B08424C8ED7C5E2BE24FF78D6B1FE26C65CFDF2B2E452834C364C`. Olivier confirms opening via shortcut and resumption of the selected text. The log confirms the display of the window and the preparation of the session. The 77 OD.AI tests pass. The old steering documents are archived outside the project and the next design work awaits the owner's request.

## 2026-11-25T22:03:35 — Start of LOT-014

Actor: Codex  
Operation: Transition Planned → In-progress at the requested resumption by Olivier.  
References: D-005, LOT-002, LOT-003, LOT-014.  
Documents: STATUS.md, Specs/014-chatgpt-provider/SPEC-014.md, Specs/014-chatgpt-provider/GATES-014.md.  
Outcome: Applied  
Summary: The dependencies are closed. Qualification starts from the library and its fixtures, with an autonomous test program under OD.AI.

## 2026-11-25T22:08:07 — LOT-014 Local Qualification

Actor: Codex  
Operation: Qualification of the account provider in OD.AI, local publication of the NuGets and the probe, evaluation of the gates and transition Ready-to-close.  
References: LOT-014, F-014-001 to F-014-003, G-014-001 to G-014-004.  
Documents: Specs/014-chatgpt-provider/CANDIDATE-014.md, Specs/014-chatgpt-provider/CONVERGENCE-014.md, STATUS.md.  
Outcome: Applied  
Summary: The shared vault provides the preview.2 renewal lock. The 78 tests and the six probe scenarios pass. Total convergence is proposed for human acceptance.

## 2026-11-25T22:11:32 — Closure of LOT-014

Actor: Codex  
Operation: Recording of Olivier's acceptance and transition Ready-to-close → Closed.  
References: LOT-014, CONVERGENCE-014, G-014-001 to G-014-004.  
Documents: Specs/014-chatgpt-provider/CONVERGENCE-014.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier accepted the total convergence of the local candidate `0.4.0-preview.2`. The four gates are PASS and the 119 manifest fingerprints were verified. The active slot is free.

## 2026-11-25T22:13:27 — Start of LOT-005

Actor: Codex  
Operation: Transition Planned → In-progress at the request of Olivier.  
References: LOT-001, LOT-002, LOT-003, LOT-005, D-005.  
Documents: STATUS.md, Specs/005-advanced-profiles-maf/SPEC-005.md, Specs/005-advanced-profiles-maf/GATES-005.md.  
Outcome: Applied  
Summary: The three dependencies are closed. The lot starts with the objective of qualifying the profiles and the lifespan of an OD.AI client in a dedicated MAF consumer. The first step resumes the `ChatClientAgent` test and the MAF `1.22.0` version already used by the core suite.

## 2026-11-25T22:55:02 — LOT-005 Local Qualification

Actor: Codex  
Operation: Qualification of advanced profiles, MAF lifecycle and the WPF editor, local publication and transition In-progress → Ready-to-close.  
References: LOT-005, F-005-001, F-005-002, G-005-001 to G-005-003.  
Documents: Specs/005-advanced-profiles-maf/CANDIDATE-005.md, Specs/005-advanced-profiles-maf/CONVERGENCE-005.md, STATUS.md.  
Outcome: Applied  
Summary: The `0.4.0-preview.3` candidate refuses inconsistent profiles returned by the store. The 85 tests and the eight scenarios of the published probe pass. Total convergence is proposed for human acceptance.

## 2026-11-25T23:05:39 — Closure of LOT-005

Actor: Codex  
Operation: Recording of Olivier's acceptance and transition Ready-to-close → Closed.  
References: LOT-005, CONVERGENCE-005, G-005-001 to G-005-003.  
Documents: Specs/005-advanced-profiles-maf/CONVERGENCE-005.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier accepted the total convergence of local candidate `0.4.0-preview.3`. The three gates are PASS and the 126 fingerprints of the manifest have been verified. The active slot is free.

## 2026-11-25T23:06:40 — Start of LOT-006

Actor: Codex  
Operation: Transition Planned → In-progress at Olivier's request.  
References: LOT-002, LOT-003, LOT-005, LOT-006, D-005.  
Documents: STATUS.md, Specs/006-embeddings/SPEC-006.md, Specs/006-embeddings/GATES-006.md.  
Outcome: Applied  
Summary: The OpenAI dependency and the reference lots for profiles and the lifecycle are closed. The lot starts with the verification of embedding contracts and the preparation of synthetic fixtures for the dedicated OD.AI consumer.

## 2026-11-25T23:22:18 — LOT-006 Local Qualification

Actor: Codex  
Operation: Implementation of embedding generators, synthetic qualification, local publication and transition In-progress → Ready-to-close.  
References: LOT-006, F-006-001, F-006-002, G-006-001 and G-006-002.  
Documents: Specs/006-embeddings/CANDIDATE-006.md, Specs/006-embeddings/CONVERGENCE-006.md, STATUS.md.  
Outcome: Applied  
Summary: Candidate `0.4.0-preview.4` exposes text embeddings via the standard .NET abstraction. The 103 tests and six probe scenarios pass. Total convergence is proposed for human acceptance.

## 2026-11-25T23:24:04 — Closure of LOT-006

Actor: Codex  
Operation: Recording of Olivier's acceptance and transition Ready-to-close → Closed.  
References: LOT-006, CONVERGENCE-006, G-006-001 and G-006-002.  
Documents: Specs/006-embeddings/CONVERGENCE-006.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier accepted the total convergence of local candidate `0.4.0-preview.4`. The two gates are PASS and the 119 fingerprints of the manifest have been verified. The active slot is free.

## 2026-11-25T23:37:44 — Expansion of the initial OD.AI core

Actor: Codex  
Operation: Recording of Olivier's approval and planning of dedicated lots.  
References: D-006, LOT-015 to LOT-020, REQ-009-005, G-009-004.  
Documents: PROJECT.md, LEDGER.md, STATUS.md, Docs/OD.AI-Specification-v0.2.md, Docs/UsageScenarios.md, Specs.  
Outcome: Applied  
Summary: The six core lots are planned with their gates. LOT-015 becomes priority and LOT-009 verifies the core coverage in the first distribution.

## 2026-11-25T23:44:28 — Start of LOT-015

Actor: Codex  
Operation: Transition Planned → In-progress at Olivier's request.  
References: D-006, LOT-001, LOT-002, LOT-005, LOT-014, LOT-015.  
Documents: STATUS.md, Specs/015-session-statistics/SPEC-015.md, Specs/015-session-statistics/GATES-015.md.  
Outcome: Applied  
Summary: Dependencies are closed. The lot starts with collection by client instance and the inventory of counters provided by the transports.

## 2026-11-25T23:49:13 — LOT-015 Local Qualification

Actor: Codex  
Operation: Delivery of the local candidate, verification of contracts and recording of evidence.  
References: LOT-015, F-015-001, G-015-001, G-015-002.  
Documents: Specs/015-session-statistics/CANDIDATE-015.md, Specs/015-session-statistics/GATES-015.md, STATUS.md.  
Outcome: Applied  
Summary: Candidate `0.4.0-preview.5` provides volatile statistics per client. The 108 tests and the six probe paths pass. The validation of the delivered path remains open.

## 2026-11-25T23:51:47 — Validation of LOT-015 gates

Actor: Codex  
Operation: Recording of Olivier's verdict on G-015-002, preparation of convergence and transition In-progress → Ready-to-close.  
References: LOT-015, G-015-001, G-015-002, CONVERGENCE-015.  
Documents: Specs/015-session-statistics/GATES-015.md, Specs/015-session-statistics/CONVERGENCE-015.md, STATUS.md.  
Outcome: Applied  
Summary: The two gates are PASS and the 119 fingerprints of candidate `0.4.0-preview.5` have been verified. Total convergence is proposed for acceptance.

## 2026-11-25T23:53:02 — Closure of LOT-015

Actor: Codex  
Operation: Recording of Olivier's acceptance and transition Ready-to-close → Closed.  
References: LOT-015, CONVERGENCE-015, G-015-001 and G-015-002.  
Documents: Specs/015-session-statistics/CONVERGENCE-015.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier accepted the total convergence of local candidate `0.4.0-preview.5`. The two gates remain PASS and the 119 fingerprints of the candidate have been verified. LOT-016 is the next lot.

## 2026-11-25T23:57:56 — Start of LOT-016

Actor: Codex  
Operation: Transition Planned → In-progress at the owner's request.  
References: D-006, LOT-002, LOT-015, LOT-016, F-016-002.  
Documents: STATUS.md, Specs/016-decisions-system-one/FINDINGS-016.md.  
Outcome: Applied  
Summary: Dependencies are closed. The survey of System One contracts from TypeSafe and Ollama provides the starting point for the qualification fixtures.

## 2026-11-26T00:07:49 — Planning LOT-021

Actor: Codex  
Operation: Recording of D-007 and registration of LOT-021 in Planned.  
References: D-007, LOT-020, LOT-021, REQ-009-005.  
Documents: LEDGER.md, STATUS.md, Docs/OD.AI-Specification-v0.2.md, Specs/021-claude-provider, Specs/009-nuget-release/SPEC-009.md.  
Outcome: Applied  
Summary: The native Claude connector is planned after the definition of advanced chat contracts and before the first distribution qualification. LOT-016 remains the active lot.

## 2026-11-26T02:30:54 — LOT-016 Local Qualification

Actor: Codex  
Operation: Delivery of local candidate and recording of automatic qualification.  
References: LOT-016, F-016-001, F-016-002, G-016-001, G-016-002.  
Documents: Specs/016-decisions-system-one/CANDIDATE-016.md, Specs/016-decisions-system-one/GATES-016.md, STATUS.md.  
Outcome: Applied  
Summary: Local candidate 0.4.0-preview.6 exposes choice, binary response, and score results for TypeSafe and Ollama System One. The 120 tests and the eight probe paths pass with fixtures. The lot awaits the human verdict on the delivered path.

## 2026-11-26T02:46:47 — Validation of LOT-016 gates

Actor: Codex  
Operation: Recording of human verdict G-016-002 and transition In-progress → Ready-to-close.  
References: LOT-016, G-016-001, G-016-002, CONVERGENCE-016.  
Documents: Specs/016-decisions-system-one/GATES-016.md, Specs/016-decisions-system-one/CONVERGENCE-016.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier validated the path of local candidate 0.4.0-preview.6. Both gates are PASS and the 123 candidate fingerprints were verified. Total convergence is submitted for acceptance.

## 2026-11-26T02:47:48 — Closure of LOT-016

Actor: Codex  
Operation: Recording of Olivier's acceptance and transition Ready-to-close → Closed.  
References: LOT-016, CONVERGENCE-016, G-016-001, G-016-002 and D-006.  
Documents: Specs/016-decisions-system-one/CONVERGENCE-016.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier accepted the total convergence of local candidate 0.4.0-preview.6. Both gates remain PASS and the 123 candidate fingerprints were verified. The active slot is free for LOT-017.

## 2026-11-26T02:48:55 — Start of LOT-017

Actor: Codex  
Operation: Transition Planned → In-progress at the owner's request.  
References: D-006, LOT-006, LOT-016, LOT-017 and F-017-002.  
Documents: STATUS.md, Specs/017-reranking/FINDINGS-017.md.  
Outcome: Applied  
Summary: Dependencies are closed. Cohere Rerank v2 is selected as the first adapter and the initial fixtures cover the return to identifiers, the limit, and error cases.

## 2026-11-26T02:56:52 — Local qualification of LOT-017

Actor: Codex  
Operation: Delivery of the local candidate and logging of the automatic qualification.  
References: LOT-017, F-017-001, F-017-002, G-017-001, G-017-002.  
Documents: Specs/017-reranking/CANDIDATE-017.md, Specs/017-reranking/GATES-017.md, STATUS.md.  
Outcome: Applied  
Summary: Local candidate 0.4.0-preview.7 provides Cohere v2 reranking. The 137 tests and the seven probe paths pass with fixtures. The 123 candidate fingerprints were verified. The lot awaits the human verdict on the delivered path.

## 2026-11-26T03:36:04 — Validation of LOT-017 gates

Actor: Codex  
Operation: Logging of the human verdict G-017-002 and transition In-progress → Ready-to-close.  
References: LOT-017, G-017-001, G-017-002, CONVERGENCE-017.  
Documents: Specs/017-reranking/GATES-017.md, Specs/017-reranking/CONVERGENCE-017.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier validated the path of local candidate 0.4.0-preview.7. Both gates are PASS and the 123 candidate fingerprints were verified. Total convergence is submitted for acceptance.

## 2026-11-26T03:51:38 — Closure of LOT-017

Actor: Codex  
Operation: Recording of Olivier's acceptance and transition Ready-to-close → Closed.  
References: LOT-017, CONVERGENCE-017, G-017-001, G-017-002 and D-006.  
Documents: Specs/017-reranking/CONVERGENCE-017.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier accepted the total convergence of local candidate 0.4.0-preview.7. Both gates remain PASS and the 123 candidate fingerprints were verified. The active slot is free for LOT-018.

## 2026-11-26T03:53:06 — Start of LOT-018

Actor: Codex  
Operation: Transition Planned → In-progress at the owner's request.  
References: D-006, LOT-002, LOT-017, LOT-018 and F-018-002.  
Documents: STATUS.md, Specs/018-speech/FINDINGS-018.md.  
Outcome: Applied  
Summary: Dependencies are closed. The presence of voice interfaces is established in the project dependency. ElevenLabs is selected as the first target for WAV fixtures in transcription and MP3 in synthesis.

## 2026-11-26T04:04:06 — Local qualification of LOT-018

Actor: Codex  
Operation: Delivery of the local candidate and logging of the automatic qualification.  
References: LOT-018, F-018-001, F-018-002, F-018-003, G-018-001, G-018-002.  
Documents: Specs/018-speech/CANDIDATE-018.md, Specs/018-speech/GATES-018.md, STATUS.md.  
Outcome: Applied  
Summary: Local candidate 0.4.0-preview.8 provides WAV transcription and MP3 synthesis via ElevenLabs. The 148 tests and the nine probe paths pass with simulated responses. The 123 candidate fingerprints were verified. The lot awaits the human verdict on the delivered path.

## 2026-11-26T04:12:39 — Validation of LOT-018 gates

Actor: Codex  
Operation: Logging of the human verdict G-018-002 and transition In-progress → Ready-to-close.  
References: LOT-018, G-018-001, G-018-002, CONVERGENCE-018.  
Documents: Specs/018-speech/GATES-018.md, Specs/018-speech/CONVERGENCE-018.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier validated the path of local candidate 0.4.0-preview.8. Both gates are PASS and the 123 candidate fingerprints were verified. Total convergence is submitted for acceptance.

## 2026-11-26T04:13:52 — Closure of LOT-018

Actor: Codex  
Operation: Recording of Olivier's acceptance and transition Ready-to-close → Closed.  
References: LOT-018, CONVERGENCE-018, G-018-001, G-018-002 and D-006.  
Documents: Specs/018-speech/CONVERGENCE-018.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier accepted the total convergence of local candidate 0.4.0-preview.8. Both gates remain PASS and the 123 fingerprints of the candidate were verified. The active slot is free for LOT-019.

## 2026-11-26T04:16:43 — Start of LOT-019

Actor: Codex  
Operation: Transition Planned → In-progress at the owner's request.  
References: D-006, LOT-002, LOT-018, LOT-019 and F-019-002.  
Documents: STATUS.md, Specs/019-image-generation/FINDINGS-019.md.  
Outcome: Applied  
Summary: Dependencies are closed. The presence and experimental nature of IImageGenerator are confirmed in the project dependency. OpenAI Images is retained as the first qualification target with simulated responses.

## 2026-11-26T04:24:03 — Local qualification of LOT-019

Actor: Codex  
Operation: Delivery of the local candidate and logging of the automatic qualification.  
References: LOT-019, F-019-001 to F-019-003, G-019-001, G-019-002.  
Documents: Specs/019-image-generation/CANDIDATE-019.md, Specs/019-image-generation/FINDINGS-019.md, Specs/019-image-generation/GATES-019.md, STATUS.md.  
Outcome: Applied  
Summary: Local candidate 0.4.0-preview.9 provides PNG, JPEG, and WebP generation via OpenAI Images and gpt-image-2.6-flare. The 163 tests and the 10 probe paths succeed on simulated responses. The 124 fingerprints of the candidate were verified. The lot awaits human verdict G-019-002.

## 2026-11-26T04:25:14 — Validation of LOT-019 gates

Actor: Codex  
Operation: Logging of the human verdict G-019-002 and transition In-progress → Ready-to-close.  
References: LOT-019, G-019-001, G-019-002, CONVERGENCE-019.  
Documents: Specs/019-image-generation/GATES-019.md, Specs/019-image-generation/CONVERGENCE-019.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier validated the path of local candidate 0.4.0-preview.9. Both gates are PASS and the 124 fingerprints of the candidate were verified. Total convergence is submitted for acceptance.

## 2026-11-26T04:26:01 — Closure of LOT-019

Actor: Codex  
Operation: Recording of Olivier's acceptance and transition Ready-to-close → Closed.  
References: LOT-019, CONVERGENCE-019, G-019-001, G-019-002 and D-006.  
Documents: Specs/019-image-generation/CONVERGENCE-019.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier accepted the total convergence of local candidate 0.4.0-preview.9. Both gates are PASS and the 124 fingerprints of the candidate were verified. The active slot is free for LOT-020.

## 2026-11-26T04:27:32 — Start of LOT-020

Actor: Codex  
Operation: Transition Planned → In-progress at the owner's request.  
References: D-006, LOT-002, LOT-005, LOT-016, LOT-019, LOT-020 and F-020-002.  
Documents: STATUS.md, Specs/020-extended-chat/FINDINGS-020.md.  
Outcome: Applied  
Summary: Dependencies are closed. OpenAI Chat Completions with gpt-5.4-mini-2026-03-17 is the first target for qualification of schema outputs, image and PDF inputs, and host-controlled tool exchanges.

## 2026-11-26T04:37:56 — Local qualification of LOT-020

Actor: Codex  
Operation: Delivery of the local candidate and logging of the automatic qualification.  
References: LOT-020, F-020-001 to F-020-003, G-020-001, G-020-002.  
Documents: Specs/020-extended-chat/CANDIDATE-020.md, Specs/020-extended-chat/FINDINGS-020.md, Specs/020-extended-chat/GATES-020.md, STATUS.md.  
Outcome: Applied  
Summary: Local candidate 0.4.0-preview.10 provides structured output, image and PDF inputs, and host-controlled function exchange via OpenAI Chat Completions. The 182 tests and the eight probe paths succeed on simulated responses. The 124 fingerprints were verified. The lot awaits human verdict G-020-002.

## 2026-11-26T04:39:01 — Validation of LOT-020 gates

Actor: Codex  
Operation: Logging of the human verdict G-020-002 and transition In-progress → Ready-to-close.  
References: LOT-020, G-020-001, G-020-002, CONVERGENCE-020.  
Documents: Specs/020-extended-chat/GATES-020.md, Specs/020-extended-chat/CONVERGENCE-020.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier validated the path of local candidate 0.4.0-preview.10. Both gates are PASS and the 124 fingerprints of the candidate were verified. Total convergence is submitted for acceptance.

## 2026-11-26T04:39:49 — Closure of LOT-020

Actor: Codex  
Operation: Recording of Olivier's acceptance and transition Ready-to-close → Closed.  
References: LOT-020, CONVERGENCE-020, G-020-001, G-020-002, D-006 and D-007.  
Documents: Specs/020-extended-chat/CONVERGENCE-020.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier accepted the total convergence of local candidate 0.4.0-preview.10. Both gates are PASS and the 124 fingerprints of the candidate were verified. The active slot is free for LOT-021.

## 2026-11-26T04:44:12 — Start of LOT-021

Actor: Codex  
Operation: Transition Planned → In-progress at the owner's request.  
References: D-007, LOT-002, LOT-005, LOT-020, LOT-021 and F-021-002.  
Documents: STATUS.md, Specs/021-claude-provider/FINDINGS-021.md.  
Outcome: Applied  
Summary: Dependencies are closed. The native Anthropic 2026-10-21 version and the Claude Sonnet 5.5 and Haiku 5.5 models are retained for simulated qualification paths.

## 2026-11-26T04:55:42 — Local qualification of LOT-021

Actor: Codex  
Operation: Delivery of the local candidate and logging of the automatic qualification.  
References: LOT-021, F-021-001 to F-021-003, G-021-001, G-021-002.  
Documents: Specs/021-claude-provider/CANDIDATE-021.md, Specs/021-claude-provider/FINDINGS-021.md, Specs/021-claude-provider/GATES-021.md, STATUS.md.  
Outcome: Applied  
Summary: Local candidate 0.4.0-preview.11 provides the Claude catalog, full and streaming chat, and advanced capabilities via the native 2026-10-21 API. The 197 tests and 13 probe paths succeed with simulated responses. The 124 candidate fingerprints were verified. The lot awaits human verdict G-021-002.

## 2026-11-26T05:02:22 — Validation of LOT-021 gates

Actor: Codex  
Operation: Logging of the human verdict G-021-002 and transition In-progress → Ready-to-close.  
References: LOT-021, G-021-001, G-021-002 and CONVERGENCE-021.  
Documents: Specs/021-claude-provider/GATES-021.md, Specs/021-claude-provider/CONVERGENCE-021.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier validated the path of local candidate 0.4.0-preview.11. Both gates are PASS and the 124 candidate fingerprints were verified. Total convergence is submitted for acceptance.

## 2026-11-26T05:03:13 — Closure of LOT-021

Actor: Codex  
Operation: Logging of Olivier's acceptance and transition Ready-to-close → Closed.  
References: LOT-021, CONVERGENCE-021, G-021-001, G-021-002 and D-007.  
Documents: Specs/021-claude-provider/CONVERGENCE-021.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier accepted the total convergence of local candidate 0.4.0-preview.11. Both gates are PASS and the 124 candidate fingerprints were verified. The active slot is free.

## 2026-11-26T05:04:28 — Start of LOT-009

Actor: Codex  
Operation: Transition Planned → In-progress at the owner's request.  
References: D-005, D-006, D-007, LOT-009.  
Documents: STATUS.md.  
Outcome: Applied  
Summary: Mandatory dependencies are closed. Local qualification resumes packages 0.4.0-preview.11 from LOT-021 with 0.4.0-preview.10 as the return point. The scope retains the core and excludes the administration of lots 007 and 008.

## 2026-11-26T07:43:13 — Local qualification of LOT-009

Actor: Codex  
Operation: Delivery of the distribution candidate on an isolated stream and logging of the automatic qualification.  
References: LOT-009, F-009-001, F-009-002, G-009-001 to G-009-004.  
Documents: Specs/009-nuget-release/CANDIDATE-009.md, Specs/009-nuget-release/FINDINGS-009.md, Specs/009-nuget-release/GATES-009.md, STATUS.md.  
Outcome: Applied  
Summary: Packages 0.4.0-preview.11 are installed from the local stream. The 197 tests and 81 paths of the ten probes pass. The two fixture profiles are preserved between preview.10, preview.11 and the return to preview.10. The 108 fingerprints were verified. The lot awaits human verdict G-009-003. Any public distribution requires a separate authorization.

## 2026-11-26T07:48:41 — Validation of LOT-009 gates

Actor: Codex  
Operation: Logging of the human verdict G-009-003 and transition In-progress → Ready-to-close.  
References: LOT-009, G-009-001 to G-009-004 and CONVERGENCE-009.  
Documents: Specs/009-nuget-release/GATES-009.md, Specs/009-nuget-release/CONVERGENCE-009.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier accepted the scope and version of local NuGet candidate 0.4.0-preview.11. The four gates are PASS and the 108 fingerprints were re-verified. Total convergence on the test stream is submitted for acceptance.

## 2026-11-26T07:50:04 — Closure of LOT-009

Actor: Codex  
Operation: Logging of the owner's acceptance and transition Ready-to-close → Closed.  
References: LOT-009, CONVERGENCE-009 and G-009-001 to G-009-004.  
Documents: Specs/009-nuget-release/CONVERGENCE-009.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier accepted the total convergence of 0.4.0-preview.11 on the test stream. The four gates are PASS and the 108 fingerprints were re-verified. The active slot is free. Public distribution requires a separate authorization.

## 2026-11-26T07:57:15 — Start of LOT-007

Actor: Codex  
Operation: Transition Planned → In-progress at the owner's request.  
References: LOT-001, LOT-005, LOT-006, LOT-007.  
Documents: STATUS.md.  
Outcome: Applied  
Summary: Dependencies are closed. The Ollama 0.40.18 contract serves as a reference for the fixtures. The manipulation of a real engine is subject to a separate agreement on the destination and the model.

## 2026-11-26T08:07:53 — Local qualification of LOT-007

Actor: Codex  
Operation: Delivery of the local candidate and logging of the automatic gates.  
References: LOT-007, F-007-001, F-007-002, G-007-001 to G-007-003.  
Documents: Specs/007-ollama-model-management/CANDIDATE-007.md, Specs/007-ollama-model-management/FINDINGS-007.md, Specs/007-ollama-model-management/GATES-007.md, STATUS.md.  
Outcome: Applied  
Summary: Candidate 0.4.0-preview.12 provides Ollama inventories, inspection, and explicit mutations under host authorization. The 212 tests and 14 probe paths pass with the simulated Ollama 0.40.18 contract. The 124 fingerprints were verified. G-007-003 awaits an authorized engine and model for real validation.


## 2026-11-26T08:14:00 — Real Ollama test for LOT-007

Actor: Codex  
Operation: Execution of candidate 0.4.0-preview.12 probe on the authorized local engine and gemma4:12b tag.  
References: LOT-007, G-007-003.  
Documents: Specs/007-ollama-model-management/CANDIDATE-007.md, Specs/007-ollama-model-management/GATES-007.md, STATUS.md, artifacts/lot-007-live/gemma4-12b.txt.  
Outcome: Applied  
Summary: Ollama 0.40.18 confirmed the download, loading with a 4,096 token context, and unloading. The second context confirmed that the tag remained installed without residency. The human verdict is still pending.


## 2026-11-26T08:16:17 — Validation of LOT-007 gates

Actor: Codex  
Operation: Logging of the human verdict G-007-003 and transition In-progress → Ready-to-close.  
References: LOT-007, G-007-001 to G-007-003 and CONVERGENCE-007.  
Documents: Specs/007-ollama-model-management/CANDIDATE-007.md, Specs/007-ollama-model-management/GATES-007.md, Specs/007-ollama-model-management/CONVERGENCE-007.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier validated the gemma4:12b test on Ollama 0.40.18. The three gates are PASS for 0.4.0-preview.12. The 124 candidate fingerprints and the real log fingerprint were re-verified. Total convergence is submitted for acceptance.


## 2026-11-26T08:17:44 — Closure of LOT-007

Actor: Codex  
Operation: Recording of Olivier's acceptance and transition Ready-to-close → Closed.  
References: LOT-007, CONVERGENCE-007 and G-007-001 to G-007-003.  
Documents: Specs/007-ollama-model-management/CONVERGENCE-007.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier accepted the total convergence of local candidate 0.4.0-preview.12. The three gates are PASS and the candidate and real log fingerprints were re-verified. The active slot is free. LOT-008 remains scheduled.

## 2026-11-26T20:57:53 — Start of LOT-008

Actor: Codex  
Operation: Transition Planned → In-progress on human instruction.  
References: LOT-002, LOT-007, LOT-008 and F-008-002.  
Documents: STATUS.md, Specs/008-lm-studio/FINDINGS-008.md.  
Outcome: Applied  
Summary: Dependencies are closed. Native contract v1 is identified to prepare the fixtures. The CLI does not find an available local engine for real qualification.

## 2026-11-26T21:14:20 — New Bionic test of LOT-008

Actor: Codex  
Operation: Sequential retest of direct responses and the OD.AI client on the loaded model.  
References: LOT-008, F-008-003 and F-008-004.  
Documents: STATUS.md, Specs/008-lm-studio/FINDINGS-008.md.  
Outcome: Applied  
Summary: OD.AI discovery and streaming work. The full response fails on an empty tool_calls array. Native mutation operations remain to be qualified.

## 2026-11-26T21:21:04 — Correction and verification of chat on Bionic

Actor: Codex  
Operation: Correction of the OpenAI reader and verification on the local Bionic server.  
References: LOT-008, F-008-004 and F-008-005.  
Documents: STATUS.md, Specs/008-lm-studio/FINDINGS-008.md.  
Outcome: Applied  
Summary: 215 .NET tests successful. Full chat and OD.AI streaming validated on Bionic. Verified native refusals do not modify instances. Positive native paths remain to be qualified.

## 2026-11-26T21:29:35 — LFM3 residency test on Bionic

Actor: Codex  
Operation: Native HTTP test of loading and unloading the LFM3 Omni 2B model designated by the owner.  
References: LOT-008, F-008-006 and G-008-002.  
Documents: STATUS.md, Specs/008-lm-studio/FINDINGS-008.md.  
Outcome: Applied  
Summary: Both operations respond with HTTP 200. LFM3 remains installed without instance and Inkling retains its identity in the catalog across three readings.

## 2026-11-26T21:59:40 — Chat verification on classic LM Studio

Actor: Codex  
Operation: Comparison of the compatible chat with the results on Bionic.  
References: LOT-008, F-008-004 and F-008-007.  
Documents: STATUS.md, Specs/008-lm-studio/FINDINGS-008.md.  
Outcome: Applied  
Summary: The same OD.AI binary discovers Qwen and reads the full chat and stream on LM Studio 0.4.29+2. The full response contains the same empty tool_calls array.

## 2026-11-26T22:13:46 — Delivery of the local candidate of LOT-008

Actor: Codex  
Operation: Addition of native client v1, qualification, and preparation of human validation.  
References: LOT-008, G-008-001, G-008-002 and F-008-008.  
Documents: STATUS.md, Specs/008-lm-studio/CANDIDATE-008.md, Specs/008-lm-studio/GATES-008.md, Specs/008-lm-studio/FINDINGS-008.md.  
Outcome: Applied  
Summary: Local candidate 0.4.0-preview.13 passes the automatic tests. On classic LM Studio, the probe confirmed the download of 20,999,716 bytes and the residency cycle with Qwen as a witness. The human verdict is still pending.

## 2026-11-26T22:15:32 — Human validation and presentation of LOT-008

Actor: Codex  
Operation: Consignment of human verdict G-008-002 and transition In-progress → Ready-to-close.  
References: LOT-008, G-008-001, G-008-002 and CONVERGENCE-008.  
Documents: STATUS.md, Specs/008-lm-studio/GATES-008.md, Specs/008-lm-studio/CONVERGENCE-008.md.  
Outcome: Applied  
Summary: Olivier confirmed the result after following the requests and the models loaded in LM Studio. Both gates are PASS and the ten fingerprints are verified. Total convergence of candidate 0.4.0-preview.13 submitted for acceptance.

## 2026-11-26T22:16:55 — Closing of LOT-008

Actor: Codex  
Operation: Recording of the human decision and transition Ready-to-close → Closed.  
References: LOT-008, CONVERGENCE-008 and G-008-001 to G-008-002.  
Documents: Specs/008-lm-studio/CONVERGENCE-008.md, STATUS.md.  
Outcome: Applied  
Summary: Olivier accepted the total convergence of local candidate 0.4.0-preview.13. Both gates are PASS and the ten fingerprints were re-verified. The active slot is free.

## 2026-11-26T22:24:49 — Start of LOT-022

Actor: Codex  
Operation: Planning and starting of executable examples on human instruction.  
References: LOT-022.  
Documents: STATUS.md, Specs/022-executable-samples/SPEC-022.md, Specs/022-executable-samples/GATES-022.md.  
Outcome: Applied  
Summary: Each new project illustrates a public capability and provides its verification mode.

## 2026-11-26T22:44:51 — Delivery of the LOT-022 catalog

Actor: Codex  
Operation: Delivery, verification of examples and transition In-progress → Ready-to-close.  
References: LOT-022, F-022-001, G-022-001, G-022-002 and CONVERGENCE-022.  
Documents: STATUS.md, samples/README.md, Specs/022-executable-samples/CANDIDATE-022.md, Specs/022-executable-samples/GATES-022.md, Specs/022-executable-samples/CONVERGENCE-022.md.  
Outcome: Applied  
Summary: The 60 projects are inventoried and compiled. The 17 autonomous verifications, the 224 .NET tests and the targeted tests on LM Studio, Ollama and WPF are successful.

## 2026-11-26T23:19:09 — English translation for publication

Actor: Codex  
Operation: Replaced French project documentation with English in place and translated the built-in GraniteTranslate example.  
Documents: README.md, PROJECT.md, RULES.md, LEDGER.md, STATUS.md, HISTORY.md, Docs/, Specs/, and samples/README.md.  
Outcome: Applied  
Summary: Verified the translated Markdown links and anchors, passed all 224 .NET tests, checked the 60-project sample catalog and 17 standalone checks, and verified both GraniteTranslate directions against a simulated provider.

## 2026-11-26T23:34:38 — Pre-publication workspace cleanup

Actor: Codex  
Operation: Removed generated build output and disposable local caches before GitHub publication.  
Outcome: Applied  
Summary: Retained the SAW documentation and qualification evidence. Verified all 124 distinct linked evidence paths and passed 224 .NET tests from an isolated build directory, then removed the verification output.

## 2026-11-26T23:38:23 — Public GitHub README and S.A.W. bootstrap

Actor: Codex  
Operation: Moved the project working protocol to SAW-BOOTSTRAP.md and created the public README.md.  
References: D-008.  
Documents: README.md, SAW-BOOTSTRAP.md, AGENTS.md, LEDGER.md, and Specs/.  
Outcome: Applied  
Summary: Verified local links in the overview, the bootstrap, and the agent instructions. All 84 lot artifacts link directly to the working protocol.

## 2026-11-26T23:51:40 — LOT-022 closure and LOT-023 start

Actor: Codex  
Operation: Recorded the owner's acceptance of total convergence, closed LOT-022, and started release qualification.  
References: LOT-022, LOT-023, D-009.  
Outcome: Applied  
Summary: The two LOT-022 gates remain PASS on the identified catalog. The owner authorized preparation and qualification of 1.0.0.

## 2026-11-26T23:57:19 — 1.0.0 candidate qualified

Actor: Codex  
Operation: Built and verified the first stable-version candidate and the bilingual developer guide.  
References: LOT-023, G-023-001, G-023-002.  
Outcome: Applied  
Summary: Release build, 224 tests, 17 sample checks, isolated package consumers, guide checks, and NuGet.org dependency checks passed. Owner acceptance remains pending.

## 2026-11-26T23:58:55 — 1.0.0 Git publication authorized

Actor: Codex  
Operation: Recorded the owner instruction to commit, tag V100, and push the qualified 1.0.0 candidate to GitHub.  
References: LOT-023, candidate commit 661c1e9.  
Outcome: Applied  
Summary: The instruction authorizes Git publication of the candidate. NuGet.org distribution and verification remain pending.

## 2026-11-27T05:17:15 — Supplemental V100 qualification

Actor: Codex
Operation: Hardened the Claude, loopback transport, and WPF regression tests.
References: LOT-023, V100.
Outcome: Applied
Summary: All 236 tests passed on Windows, including package replays, and all 229 core tests passed from the V100 package on Linux. A dedicated Ollama instance completed a real streaming request. [Candidate evidence](Specs/023-release-1.0.0/CANDIDATE-023.md#supplemental-qualification-before-nugetorg).

## 2026-11-27T05:24:25 — OD.AI 1.0.1 release packaging

Actor: Codex
Operation: Advanced both packages to 1.0.1 and prepared the V101 release.
References: LOT-023 and V100 supplemental qualification.
Outcome: Applied
Summary: Release build passed without warnings or errors, all 236 tests passed, and independent consumers installed and executed both 1.0.1 packages.

## 2026-11-28T03:25:22 — ChatGPT session rejection

Actor: Codex
Operation: Updated ChatGPT account recovery on codex/chatgpt-session-rejection.
References: V101, REQ-014-002, REQ-014-003.
Outcome: Applied locally
Summary: Catalogue and inference rejections clear the matching credentials under the shared vault lease. Concurrent renewal, explicit policy restrictions, quotas, and temporary failures preserve valid credentials. All 244 Release tests and the eight synthetic account probe checks passed.

## 2026-11-28T03:36:55 — OD.AI 1.0.2 release qualification

Actor: Codex
Operation: Advanced OD.AI and OD.AI.Wpf to 1.0.2 for the ChatGPT session rejection fix.
References: d60aca8 and the owner's authorization for the GitHub and NuGet.org releases.
Outcome: Applied
Summary: The Release solution built with zero warnings and zero errors. All 244 automated tests and eight synthetic account probe checks passed.

## 2026-11-28T07:23:34 — Ollama model references and response metrics

Actor: Codex
Operation: Added installed Hugging Face model references to Ollama administration and exposed typed per-response generation metrics.
References: REQ-007-001 to REQ-007-004 and the TextAid integration proof of concept.
Outcome: Applied locally
Summary: All 249 Release tests passed. An isolated Ollama server preloaded a local Granite model under a Hugging Face-style alias and returned duration and token measurements through the new public API.

## 2026-11-28T07:27:21 — OD.AI 1.0.3 release qualification

Actor: Codex
Operation: Advanced OD.AI and OD.AI.Wpf to 1.0.3.
References: b39943c and the owner's release authorization.
Outcome: Applied
Summary: All 249 Release tests passed. The release adds installed Hugging Face model references to Ollama administration and public per-response generation metrics.

## 2026-12-08T22:02:57 — Release documentation reconciled

Actor: Codex

Operation: Aligned the developer guide with 1.0.3, recorded the owner's V100 GitHub authorization in G-023-003, and identified the design baselines and the canonical S.A.W. specification.

References: LOT-023, D-003, D-007, and the 2026-11-26 V100 authorization above.

Outcome: Applied locally

Summary: GitHub lists V100 through V103. The two NuGet indexes list 1.0.1 through 1.0.3. The 1.0.0 candidate retains its original local-feed qualification and the later package replay evidence. [GitHub releases](https://github.com/odahan/OD.AI/releases) · [OD.AI index](https://api.nuget.org/v3-flatcontainer/od.ai/index.json) · [OD.AI.Wpf index](https://api.nuget.org/v3-flatcontainer/od.ai.wpf/index.json).

## 2026-12-08T22:24:11 — Patch release documentation procedure

Actor: Codex

Operation: Added a release record checklist to LOT-023 and a release tracking section to STATUS. Confirmed the historical labels and dates on the use cases and v0.2 design baseline.

Outcome: Applied locally

Summary: The checklist records publication evidence by channel, requires a history entry and a candidate table row, and keeps pending source changes separate from the latest verified release. [Release record checklist](Specs/023-release-1.0.0/CANDIDATE-023.md#release-record-checklist) · [Release tracking](STATUS.md#release-tracking).

## 2026-12-08T22:40:45 — OD.AI 1.0.4 GitHub tag published

Actor: Codex

Operation: Qualified OD.AI and OD.AI.Wpf 1.0.4, created release commit `606450ec0d7c7f318f391e9995d7bd0f92b07267`, and pushed `main` and annotated tag `V104` under Olivier Dahan's authorization in the project conversation.

Outcome: Applied. The remote tag resolves to the release commit.

Summary: The Release build had zero warnings and errors. All 315 tests and 17 sample checks passed, and both packages ran in isolated consumers installed from a local feed. Combined coverage reached 91.6% of lines and 75.7% of branches. [Release notes](RELEASE-NOTES.md) · [GitHub tag V104](https://github.com/odahan/OD.AI/tree/V104) · [Local coverage report](artifacts/lot-023/v104/coverage/report/index.html).

## 2026-12-09T12:33:04 — OD.AI 1.0.4 NuGet.org distribution verified

Actor: Codex

Operation: Published the two 1.0.4 packages to NuGet.org under the owner's authorization and verified both from the public feed.

Outcome: Applied. Both packages are publicly indexed and restore successfully.

Summary: Isolated core and WPF consumers built and ran after restoring from NuGet.org. Both package manifests identify the V104 commit `606450ec0d7c7f318f391e9995d7bd0f92b07267`, and the restored assembly hashes match the submitted packages. [OD.AI 1.0.4](https://www.nuget.org/packages/OD.AI/1.0.4) · [OD.AI.Wpf 1.0.4](https://www.nuget.org/packages/OD.AI.Wpf/1.0.4).
