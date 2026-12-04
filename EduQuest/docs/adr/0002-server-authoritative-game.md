# ADR 0002 — Server-authoritative challenges and economy

**Status:** Accepted

## Context
The client is a WebAssembly app: anything it computes can be modified in the browser's dev tools.

## Decision
The server generates each challenge, keeps the correct answers, validates every answer, computes stars, XP and
coins, and enforces purchases, playtime limits and hint limits (one per question). The client only renders and
sends indices. A session expires after 2 hours; abandoned sessions are purged (ADR 0009).

## Consequences
+ Rewards cannot be forged; parents can trust the dashboard numbers.
− One round-trip per answer (acceptable: < 50 ms on a LAN, and gives instant pedagogical feedback with the explanation).
