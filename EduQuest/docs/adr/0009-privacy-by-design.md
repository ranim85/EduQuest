# ADR 0009 — Privacy by design (GDPR / children's data)

**Status:** Accepted

## Decision
* Data minimisation: children have no account, e-mail or password — a first name, an age and progress only.
* Right of access/portability: `GET /api/account/export` (full JSON). Right to erasure: `POST /api/account/delete`
  (password re-entered), cascading to profiles, classes, sessions.
* Storage limitation: `RetentionWorker` purges completed sessions after 365 days and abandoned ones after 2 days.
* No third-party trackers or advertising; strict security headers and a Content-Security-Policy in production.
* The AI provider never receives personal data (ADR 0005). Teachers see only their own students.
* Every adult area sits behind the parental gate on shared devices.

## Consequences
+ Defensible against GDPR art. 5, 8, 15, 17, 20 and the CNIL recommendations for minors' data.
− Aggregated statistics survive only as counters on the profile once detailed sessions are purged.
