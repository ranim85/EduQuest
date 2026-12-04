# ADR 0005 — AI hint companion behind a port, a safety policy and a fallback

**Status:** Accepted

## Context
A generative "companion" adds real value (personalised hints) but must never: leak the answer, show a link,
say something inappropriate to a 6-year-old, receive personal data, or break the game when offline.

## Decision
* `IHintProvider` port with ordered providers: the OpenAI-compatible adapter (Order 0, optional, 5 s timeout)
  then `TemplateHintProvider` (Order 100, offline hints for all 33 skills in FR/EN/AR).
* Every text passes `HintSafetyPolicy`: max 220 chars, no URL, blocked words, and an answer-leak detector.
  A rejected AI text silently falls back to the template.
* The AI request contains only the question and the age; never a name or id.
* One hint per question, enforced by the domain (`ChallengeQuestion.MarkHintUsed`), counted in the stats.

## Consequences
+ Works fully offline and in CI; the AI is an enhancement, not a dependency.
+ Any vendor (OpenAI, Azure OpenAI, Mistral, local Ollama) through configuration only.
− The policy is a deny-list; it is deliberately conservative (false positives fall back to templates).
