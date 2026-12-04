#!/usr/bin/env bash
# Creates an EF Core migration for one provider (migrations are provider-specific).
#   ./scripts/add-migration.sh InitialCreate            -> PostgreSQL (default)
#   ./scripts/add-migration.sh InitialCreate Sqlite     -> SQLite
# At startup the API applies migrations when they exist, otherwise it creates the schema (EnsureCreated).
set -euo pipefail
NAME="${1:?usage: add-migration.sh <Name> [Postgres|Sqlite]}"
PROVIDER="${2:-Postgres}"
cd "$(dirname "$0")/.."
dotnet tool restore
EDUQUEST_DB_PROVIDER="$PROVIDER" dotnet ef migrations add "$NAME" \
  --project src/EduQuest.Infrastructure \
  --startup-project src/EduQuest.Infrastructure \
  --output-dir "Persistence/Migrations/$PROVIDER"
echo "Migration '$NAME' created for $PROVIDER in src/EduQuest.Infrastructure/Persistence/Migrations/$PROVIDER"
