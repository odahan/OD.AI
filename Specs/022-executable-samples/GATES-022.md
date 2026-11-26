# Gates — LOT-022

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## G-022-001 — Sample index and build

Type: AUTO  
Status: PASS  
Defined at: 2026-11-26T22:24:49  
Condition: REQ-022-001, REQ-022-002. The new projects are included in the solution. Each project is referenced in the index and has a command and a usage sheet.  
Method: Verify the files and links in the index, then compile the solution.  
Tested at: 2026-11-26T22:44:51  
Evaluated result: [Catalog Manifesto](../../artifacts/lot-022/manifest-sha256.txt), API OD.AI 0.4.0-preview.13.  
Result: 60 projects compiled in Release without errors or warnings. Guides, commands, paths, and 204 local links verified.  
Evidence: [Compilation](../../artifacts/lot-022/build.txt) · [Links](../../artifacts/lot-022/links.txt).

## G-022-002 — Execution and regression

Type: AUTO  
Status: PASS  
Defined at: 2026-11-26T22:24:49  
Condition: REQ-022-003. The selected independent paths succeed and the OD.AI and OD.AI.Wpf tests pass.  
Method: Execute the selected local examples on test data, then the .NET suite.  
Tested at: 2026-11-26T22:44:51  
Evaluated result: Same catalog of sources and projects as G-022-001.  
Result: 17 autonomous verifications and 224 .NET tests passed, with real reads on LM Studio and Ollama, one embeddings test on HTTP fixture, and two WPF startups.  
Evidence: [Candidate and logs](CANDIDATE-022.md).
