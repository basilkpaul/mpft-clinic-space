<#
.SYNOPSIS  Creates a new EF Core migration after you change an entity or a configuration.
.EXAMPLE   ./scripts/add-migration.ps1 -Name AddRoomNumberToBuilding
#>
param([Parameter(Mandatory = $true)][string]$Name)
. "$PSScriptRoot/_ef-common.ps1"
Invoke-Ef migrations add $Name --output-dir Persistence/Migrations
Write-Host "Review the generated files in backend/src/ClinicSpace.Infrastructure/Persistence/Migrations, then run ./scripts/update-database.ps1"
