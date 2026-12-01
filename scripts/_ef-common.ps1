# Shared settings for the EF Core helper scripts.
$ErrorActionPreference = 'Stop'
$BackendDir = Join-Path $PSScriptRoot '..\backend'
$EfArgs = @('--project', 'src/ClinicSpace.Infrastructure', '--startup-project', 'src/ClinicSpace.Api')

function Invoke-Ef {
    param([Parameter(ValueFromRemainingArguments = $true)][string[]]$Arguments)
    Push-Location $BackendDir
    try {
        dotnet tool restore | Out-Null
        dotnet tool run dotnet-ef @Arguments @EfArgs
        if ($LASTEXITCODE -ne 0) { throw "dotnet ef failed with exit code $LASTEXITCODE" }
    }
    finally { Pop-Location }
}
