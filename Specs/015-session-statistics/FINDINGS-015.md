# Findings — LOT-015

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## F-015-001 — Initial qualification point

Status: RESOLVED LOCALLY  
Found at: 2026-11-25T23:37:44  
Finding: Current transports do not report the same counters depending on the provider and response mode. The event flow may lose elements during saturation.  
Destinations: Local  
Impact: Calls directly feed an aggregate held by the client. Usage is tracked by measurement, with a maximum observation per call. The last known counter of each measurement is retained if a provider sends multiple blocks.
Evidence: [Client implementation](../../src/OD.AI/ProviderChatClient.cs) · [Contract and availability in the NuGet](../../src/OD.AI/Package.md).
