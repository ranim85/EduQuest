# ADR 0001 — Clean Architecture with a rich domain model

**Status:** Accepted

## Context
The game rules (XP, coins, keys, difficulty, mastery, playtime) are the product. They must be testable without a
database or a browser, and the project must show professional .NET structure for an academic jury.

## Decision
Six projects with an inward-only dependency rule:
`Domain` (pure C#) ← `Application` (use cases + ports) ← `Infrastructure` (EF Core, PBKDF2, HTTP AI adapter)
← `Api` (composition root). `Contracts` (DTOs) is shared by `Application` and the Blazor `Web` client, which never
sees the domain. Aggregates (`Player`, `ChallengeSession`, `Classroom`, `CustomQuestion`) protect their invariants:
no public setters, read-only collections, behaviour methods that raise `DomainException` with stable error codes.

## Consequences
+ 147 domain/application tests run in milliseconds, without I/O.
+ Persistence or UI technology can change without touching the rules (proved by adding PostgreSQL, ADR 0006).
− More files and mapping code (`ContractMapper`) than a CRUD template.
The rule is enforced by tests, not by discipline (ADR 0011).
