<#
.SYNOPSIS  Drops the local development database and recreates it from the migrations (seed data is
           added on the next API start). Never point this at a shared database.
#>
. "$PSScriptRoot/_ef-common.ps1"
Invoke-Ef database drop --force
Invoke-Ef database update
