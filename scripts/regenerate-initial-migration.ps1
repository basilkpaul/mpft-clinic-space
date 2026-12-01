<#
.SYNOPSIS  Re-creates the InitialCreate migration from the current model using the official EF tool.
.DESCRIPTION
  Use this ONLY before the database has been deployed anywhere shared, for example if the
  MigrationsTests unit test reports pending model changes. It deletes Persistence/Migrations and
  generates InitialCreate again. Afterwards, drop and recreate your local database:
      dotnet ef database drop --force   (or ./scripts/reset-database.ps1)
      ./scripts/update-database.ps1
#>
. "$PSScriptRoot/_ef-common.ps1"
$migrations = Join-Path $BackendDir 'src\ClinicSpace.Infrastructure\Persistence\Migrations'
if (Test-Path $migrations) { Get-ChildItem $migrations -Filter *.cs | Remove-Item -Force }
Invoke-Ef migrations add InitialCreate --output-dir Persistence/Migrations
Write-Host 'InitialCreate regenerated. Run the unit tests, then commit the Migrations folder.'
