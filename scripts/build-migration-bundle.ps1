<#
.SYNOPSIS  Builds a self-contained migration bundle (efbundle.exe) for deployment servers that have no SDK.
.EXAMPLE   ./scripts/build-migration-bundle.ps1
           ./artifacts/efbundle.exe --connection "Server=...;Database=MpftClinicSpace;..."
#>
. "$PSScriptRoot/_ef-common.ps1"
$out = Join-Path $PSScriptRoot '..\artifacts\efbundle.exe'
New-Item -ItemType Directory -Force -Path (Split-Path $out) | Out-Null
Invoke-Ef migrations bundle --self-contained -r win-x64 --force --output $out
Write-Host "Written $out"
