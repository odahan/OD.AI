# Rules

## R-001 — Targets and dependencies

Status: ACTIVE  
Source: Initial project rule  
Rule: Target .NET 10. Distribute the OD.AI core and the optional OD.AI.Wpf layer under two public packages. Use Microsoft.Extensions.AI for chat and embeddings. Keep the core independent of WPF, MAF and business logic. Reserve WPF and CommunityToolkit.Mvvm for the interface layer or hosts.  
Replaces: None  
Replaced by: None

## R-002 — Asynchronous execution

Status: ACTIVE  
Source: Initial project rule  
Rule: Expose OD.AI operations asynchronously and execute their work outside the host's main thread, including validation, in-memory resolution, storage, provider calls, hooks and effective cleanup. Independent operations and flows must be able to progress concurrently. Propagate cancellation.  
Replaces: None  
Replaced by: None

## R-003 — Destination, secrets, and account-based access

Status: ACTIVE  
Source: Initial project rule  
Rule: Resolve the destination explicitly and isolate configuration and credentials by host. Never change the provider, model, or endpoint silently. The core must deny Sign in with ChatGPT to a host declared as closed source. Follow the applicable access contract, registration requirements, and permissions for each application.  
Replaces: None  
Replaced by: None

## R-004 — Logging

Status: ACTIVE  
Source: Initial project rule  
Rule: Provide optional structured events, without imposing a logging mechanism on the host. Inference remains independent of event acceptance. Exclude secrets, business content and sensitive data from core events.  
Replaces: None  
Replaced by: None

## R-005 — Code and build conventions

Status: ACTIVE  
Source: Initial project rule  
Rule: Develop application interfaces and texts in English. Write XML documentation comments in English and maintain readable code. Explicitly add `-m:1` to any `dotnet build` or `dotnet test` command.  
Replaces: None  
Replaced by: None

## R-006 — Tests, evidence, and dates

Status: ACTIVE  
Source: Initial project rule  
Rule: Standard tests use mocks, synthetic data, and dummy secrets. Run live tests or tests that change model residency separately. Identify each evaluated result. Use the default SAW timestamp format, `YYYY-MM-DDTHH:mm:ss`, in the project's Europe/Paris time zone.  
Replaces: None  
Replaced by: None

## R-007 — Usage and lifetime

Status: ACTIVE  
Source: Initial project rule  
Rule: Return an IChatClient directly in a single statement for an immediate, anonymous target. Make persistence explicit. Acquire a client for a request, stream, or MAF execution, and define who owns it. Handle the standard interface's synchronous Dispose without blocking the calling thread.  
Replaces: None  
Replaced by: None

## R-008 — Standalone qualification

Status: ACTIVE  
Source: D-005  
Rule: Develop and qualify the library and its packages in OD.AI. Integration proofs use dedicated programs under `samples/` or `tests/`, ephemeral consumer projects, and synthetic fixtures from the project. Modifications and validations of existing applications fall under their respective projects.  
Replaces: None  
Replaced by: None
