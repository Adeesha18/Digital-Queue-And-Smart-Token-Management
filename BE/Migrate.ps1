[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateSet('Add', 'Update', 'Check')]
    [string]$Action,
    [ValidatePattern('^[A-Za-z][A-Za-z0-9_]*$')]
    [string]$Name
)

$ErrorActionPreference = 'Stop'
if (($Action -eq 'Add') -ne [bool]$Name) {
    throw 'Specify -Name only for Add. Example: .\Migrate.ps1 Add -Name AddServiceHours'
}

Push-Location $PSScriptRoot
try {
    dotnet build DigitalQueue.slnx
    if ($LASTEXITCODE -ne 0) { throw 'Backend build failed. EF was not run.' }

    npm.cmd --prefix ../FE run build
    if ($LASTEXITCODE -ne 0) { throw 'Frontend build failed. EF was not run.' }

    if ($Action -eq 'Check') { return }
    $ef = Join-Path $PSScriptRoot '.tools/dotnet-ef.exe'
    $options = @('--project', 'DigitalQueue.Data', '--startup-project', 'DigitalQueue', '--no-build')
    if ($Action -eq 'Add') {
        & $ef migrations add $Name @options
    } else {
        & $ef database update @options
    }
    if ($LASTEXITCODE -ne 0) { throw "EF $Action failed." }
} finally {
    Pop-Location
}
