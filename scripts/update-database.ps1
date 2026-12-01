<#
.SYNOPSIS  Applies all pending EF Core migrations to the database in the configured connection string
           (appsettings.json -> user secrets -> environment variables). Creates the database if needed.
.EXAMPLE   ./scripts/update-database.ps1
#>
. "$PSScriptRoot/_ef-common.ps1"
Invoke-Ef database update
