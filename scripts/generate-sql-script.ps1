<#
.SYNOPSIS  Generates an idempotent T-SQL script of all migrations (safe to run on any version of the
           database) for DBA review or a release pipeline. Output: database/ClinicSpace.migrations.sql
#>
. "$PSScriptRoot/_ef-common.ps1"
$out = Join-Path $PSScriptRoot '..\database\ClinicSpace.migrations.sql'
New-Item -ItemType Directory -Force -Path (Split-Path $out) | Out-Null
Invoke-Ef migrations script --idempotent --output $out
Write-Host "Written $out"
