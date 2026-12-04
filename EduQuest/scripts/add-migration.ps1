# Windows equivalent of add-migration.sh
#   ./scripts/add-migration.ps1 InitialCreate            (PostgreSQL)
#   ./scripts/add-migration.ps1 InitialCreate Sqlite
param([Parameter(Mandatory = $true)][string]$Name, [ValidateSet("Postgres", "Sqlite")][string]$Provider = "Postgres")
$ErrorActionPreference = "Stop"
Set-Location (Join-Path $PSScriptRoot "..")
dotnet tool restore
$env:EDUQUEST_DB_PROVIDER = $Provider
dotnet ef migrations add $Name --project src/EduQuest.Infrastructure --startup-project src/EduQuest.Infrastructure --output-dir "Persistence/Migrations/$Provider"
