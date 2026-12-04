# ADR 0011 — Executable architecture rules and mutation testing

**Status:** Accepted

## Decision
* `EduQuest.ArchitectureTests` (reflection + csproj graph, no extra library): Domain and Contracts reference only the
  BCL; Application only Domain and Contracts; no EF/ASP.NET in inner layers; an allow-list of project references;
  central package versions; no public setters or mutable collections on entities; use cases sealed behind
  interfaces; every controller authenticated, anonymous endpoints limited to sign-in/up, role areas behind policies.
* Stryker.NET mutates the domain rules and entities (`stryker-config.json`, break threshold 60 %) in CI.

## Consequences
+ The first run already found a real defect: `ChallengeQuestion.Options` exposed a mutable `List<string>`; it is now
  `IReadOnlyList<string>`.
+ Code coverage says what was executed; the mutation score says what is actually verified.
− Mutation testing is slow, so it runs on pushes to `main` only.
