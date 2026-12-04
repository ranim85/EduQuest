# ADR 0008 — Installable PWA instead of a .NET MAUI app

**Status:** Accepted

## Context
Tablets are the main device in classrooms and families. A MAUI app would duplicate the UI (or wrap it in a
BlazorWebView), require store accounts and per-platform builds, and the 3D world relies on WebGL anyway.

## Decision
Make the existing Blazor WebAssembly client a Progressive Web App: web manifest with maskable icons, a published
service worker caching the app shell with integrity hashes (API and SignalR never cached), standalone display.

## Consequences
+ One code base, installable on Android, iPadOS, Windows, ChromeOS, macOS — no store review, instant updates.
+ Opens offline after the first visit (game state still needs the server, by design: ADR 0002).
− No native push notifications on older iOS versions; acceptable for the target.
