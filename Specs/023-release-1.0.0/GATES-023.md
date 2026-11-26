# Gates — LOT-023

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## G-023-001 — Release build and regressions

Type: AUTO  
Status: PASS  
Defined at: 2026-11-26T23:50:31  
Condition: REQ-023-003. The Release solution builds, and the automated .NET tests and standalone sample checks pass.  
Method: Run the solution build, .NET test suites, and sample verification script.  
Tested at: 2026-11-26T23:56:42  
Evaluated result: [OD.AI 1.0.0 candidate](CANDIDATE-023.md).  
Result: Zero build warnings or errors, 224 tests passed, and 17 standalone checks passed.  
Evidence: [Build, test, and sample records](CANDIDATE-023.md#qualification).

## G-023-002 — Guide and package consumption

Type: AUTO  
Status: PASS  
Defined at: 2026-11-26T23:50:31  
Condition: REQ-023-001 and REQ-023-002. Guide links and language behavior work. Both packages have the intended version, license, and repository metadata and work from an isolated package feed.  
Method: Check the HTML and its links, inspect the NuGet manifests, and build and run .NET and WPF consumers with package references.  
Tested at: 2026-11-26T23:56:42  
Evaluated result: [OD.AI 1.0.0 candidate](CANDIDATE-023.md).  
Result: Both consumers executed with the candidate packages. Version, license, WPF dependency, release DLL identity, example links, and the language switch passed.  
Evidence: [Guide and package records](CANDIDATE-023.md#qualification).

## G-023-003 — Acceptance of the release candidate

Type: HUMAN  
Status: TO TEST  
Defined at: 2026-11-26T23:50:31  
Condition: REQ-023-004. The owner accepts the identified 1.0.0 candidate for public release.
