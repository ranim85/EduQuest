# ADR 0003 — Open, interleaved world instead of sequential themes

**Status:** Accepted (supersedes the v1 linear unlocking)

## Context
In v1 each themed zone unlocked by player level, so a child effectively finished all of Mathematics before
seeing Reading. Learning-science research (interleaved and spaced practice: Rohrer & Taylor 2007; Kornell & Bjork 2008)
shows that mixing subjects improves long-term retention compared with blocked practice.

## Decision
* Zones stay themed (a strong spatial cue for young children: "the forest is for reading") but all four open at once.
* Each zone gives a crystal key at station 3; the castle (mixed final challenges) needs the 4 keys.
* A daily "island tour" rewards 3 different subjects per day (+30 coins).
* The recommendation beam points to homework first, then a subject not played today, then the weakest.
* Every challenge from station 3 on contains one interleaved review question from another subject.

## Consequences
+ Variety without losing the readable geography of the island.
+ Progress is no longer blocked by one difficult subject.
− Slightly more complex progression logic (covered by `PlayerTests`).
