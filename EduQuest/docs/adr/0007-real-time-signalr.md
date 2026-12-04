# ADR 0007 — SignalR for live parent/teacher notifications

**Status:** Accepted

## Context
Parents and teachers want to see progress as it happens (a key earned, homework done, time limit reached).

## Decision
The Application layer publishes `LiveEventDto` through the `IAccountNotifier` port; the API adapter pushes it with a
strongly typed SignalR hub (`/hubs/live`). Each connection joins only the group of its own account (from the JWT
`sub` claim); clients cannot send messages. The token travels in the `access_token` query string only for this path.
Notification failures are logged and never fail the game request.

## Alternatives
Polling (wasteful, delayed), Server-Sent Events (one-way is enough, but SignalR brings reconnection, groups and a
typed client for free in .NET).

## Consequences
+ Live dashboards; foundation for a future real-time multiplayer mode.
− Sticky sessions or a Redis backplane needed if the API is scaled out (documented in the README).
