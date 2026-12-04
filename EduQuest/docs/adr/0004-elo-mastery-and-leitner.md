# ADR 0004 — Elo skill mastery + Leitner spaced repetition

**Status:** Accepted

## Context
"75 % in Maths" says nothing actionable. Parents and teachers need to know *which skill* (tables? subtraction with
carry?) is weak, and forgotten skills must come back at the right time.

## Decision
* 33 skills in a catalogue (`SkillCatalog`), each generated question tagged with its skill.
* Mastery per skill = Elo rating: item rating `700 + 100·difficulty`, K = 64 for the first 10 attempts then 32.
  Displayed mastery = expected success at the child's current difficulty (≥ 80 % mastered, < 50 % struggling).
* A wrong answer puts the skill in Leitner box 1; each later success promotes it (1, 3, 7, 14, 30 days);
  graduating box 5 removes it. Max 40 items.
* The challenge factory targets the weakest skill in 35 % of slots and spends the last slot on a due review.

## Alternatives
Bayesian Knowledge Tracing (needs per-skill calibrated parameters we do not have); SM-2 (designed for flash cards
rated by the learner — children cannot rate their own recall reliably).

## Consequences
+ Explainable numbers (shown with their meaning in the dashboard), cheap to compute, no ML infrastructure.
− Elo constants are heuristics; they are isolated in `MasteryRules` and covered by tests so they can be tuned.
