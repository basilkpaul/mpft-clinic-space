#!/usr/bin/env bash
# EF Core helper for macOS/Linux. Usage:
#   ./scripts/ef.sh init                   # one-time: generate the InitialCreate migration
#   ./scripts/ef.sh update                 # apply migrations (database update)
#   ./scripts/ef.sh add <Name>             # add a migration
#   ./scripts/ef.sh script                 # idempotent SQL -> database/ClinicSpace.migrations.sql
#   ./scripts/ef.sh reset                  # drop + recreate the local database
#   ./scripts/ef.sh regenerate-initial     # recreate InitialCreate (before first shared deployment only)
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT/backend"
dotnet tool restore >/dev/null
EF=(dotnet tool run dotnet-ef)
P=(--project src/ClinicSpace.Infrastructure --startup-project src/ClinicSpace.Api)
case "${1:-}" in
  update) "${EF[@]}" database update "${P[@]}" ;;
  add) "${EF[@]}" migrations add "${2:?migration name required}" --output-dir Persistence/Migrations "${P[@]}" ;;
  script) mkdir -p "$ROOT/database"; "${EF[@]}" migrations script --idempotent --output "$ROOT/database/ClinicSpace.migrations.sql" "${P[@]}" ;;
  reset) "${EF[@]}" database drop --force "${P[@]}"; "${EF[@]}" database update "${P[@]}" ;;
  init|regenerate-initial) rm -f src/ClinicSpace.Infrastructure/Persistence/Migrations/*.cs
                      "${EF[@]}" migrations add InitialCreate --output-dir Persistence/Migrations "${P[@]}" ;;
  *) sed -n '2,9p' "$0"; exit 1 ;;
esac
