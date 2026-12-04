# ADR 0006 — SQLite for development, PostgreSQL for production

**Status:** Accepted

## Context
A jury or a new developer must run the project with one command and no server; a real deployment needs a
concurrent, backed-up database.

## Decision
`Database:Provider` selects `Sqlite` (default, zero setup) or `Postgres` (docker-compose). Mappings are
provider-neutral (owned collections, JSON value conversions with value comparers). Migrations are provider-specific
and generated with `scripts/add-migration.sh <Name> [Postgres|Sqlite]` through a design-time factory; at startup the
API applies migrations when present, else creates the schema.

## Consequences
+ `dotnet run` works anywhere; `docker compose up` gives a production-like stack.
− Two migration sets to maintain once migrations are adopted.
