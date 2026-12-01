# EF Core migrations

This folder holds the EF Core migrations that create and evolve the database. The repository
ships **without** the initial migration: generate it once with the official tool, then commit
the generated files.

```powershell
cd backend
dotnet tool restore
dotnet ef migrations add InitialCreate --project src/ClinicSpace.Infrastructure --startup-project src/ClinicSpace.Api --output-dir Persistence/Migrations
# or, from the repo root: .\scripts\create-initial-migration.ps1   (macOS/Linux: ./scripts/ef.sh init)
```

This produces `<timestamp>_InitialCreate.cs`, `<timestamp>_InitialCreate.Designer.cs` and
`ClinicSpaceDbContextModelSnapshot.cs`. Analyzers skip this folder (`.editorconfig`: `generated_code = true`).

Later changes: `dotnet ef migrations add <Name> ...` (see docs/RUNNING.md, step 10).
