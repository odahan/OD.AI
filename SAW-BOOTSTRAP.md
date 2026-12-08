# S.A.W. project protocol

## Purpose of this file

Start here for the OD.AI project. Read the documents below before working on a lot.

OD.AI uses this file as its S.A.W. working protocol. The repository's [README.md](README.md) is the GitHub project overview and links here. See [D-008](LEDGER.md#d-008--separate-the-github-overview-from-the-saw-bootstrap) for this repository layout.

The project concerns OD.AI, OD.AI.Wpf and their NuGet distribution. The qualification programs are dedicated to the project in accordance with D-005 and R-008.

The [executable examples catalog](samples/README.md) indicates the projects and commands to test the public APIs.

## Protocol reference

OD.AI follows S.A.W., version **3.2**, normative revision **3.2.0-2026-09-27**, as described in the [executable specification copied to the root](SAW-3.2-SPECIFICATION-EXEC.md).

## Mandatory bootstrap

Read in order [PROJECT.md](PROJECT.md), [RULES.md](RULES.md), all active decisions in [LEDGER.md](LEDGER.md), explicitly referenced obsolete decisions, then [STATUS.md](STATUS.md). Then read the SPEC, the FINDINGS, the GATES and the CONVERGENCE of the lot if it exists. Consult [HISTORY.md](HISTORY.md) when the timeline helps to resume, audit, or reconcile an operation. Significant operations are added there as dated and attributed entries.

## Starting a lot

Prepare the SPEC, the FINDINGS and the gates of the lot before its planning according to §§5, 6 and 10. Register the lot in STATUS when these conditions are met. Verify the availability of the active slot and obtain the human start decision before proceeding to `In-progress`.

## Working on a lot

Follow the SPEC and applicable rules. Document findings in FINDINGS and update in STATUS the resumption, the available result and the remaining work. Use the reconciliation protocol of §10 after an interrupted documentary operation.

## Validating a lot

Evaluate active gates on an identifiable result according to their type. Log any verdict before a re-evaluation and examine the impacts of changes on previous verdicts. Obtain a name and a date for each applicable human validation.

## Recording a package release

Use the [LOT-023 release follow-up](Specs/023-release-1.0.0/CANDIDATE-023.md#release-record-checklist) when publishing OD.AI and OD.AI.Wpf. Update the release record and project status after verifying the published artifacts.

## Closing a lot

Follow the procedure of §7. Examine requirements, gates, findings and gaps. Prepare the convergence, obtain human acceptance of the result, verify the writings then register `Closed` in STATUS last among the state and content changes. Add the history entry after verification.

## Mutation rules

Apply the normative rules for decision, identification and retention of replaced elements. Register required decisions before application. Markdown documents and their references are sufficient to resume work.

## Human-only decisions

Respect the decisions reserved by the reference, notably launch and closure, human verdicts, substantial evolutions after startup, accepted deviations, rules, cancellation and resumption. An approval applies to the document, the result, or the transition it designates. Durable decisions belong to the LEDGER.
