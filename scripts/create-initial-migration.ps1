<#
.SYNOPSIS  Generates the InitialCreate migration from the current model (one-time set-up).
.DESCRIPTION
  Run once after cloning, then commit backend/src/ClinicSpace.Infrastructure/Persistence/Migrations.
  Safe to re-run before the database has been deployed anywhere shared (it replaces the folder's
  .cs files). Afterwards create the database with ./scripts/update-database.ps1
#>
. "$PSScriptRoot/_ef-common.ps1"
$migrations = Join-Path $BackendDir 'src\ClinicSpace.Infrastructure\Persistence\Migrations'
if (Test-Path $migrations) { Get-ChildItem $migrations -Filter *.cs | Remove-Item -Force }
Invoke-Ef migrations add InitialCreate --output-dir Persistence/Migrations
Write-Host 'InitialCreate generated. Run the unit tests, then commit the Migrations folder.'
