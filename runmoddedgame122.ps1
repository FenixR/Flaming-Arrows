[CmdletBinding()]
param(
    [switch]$SkipBuild,
    [switch]$NoWait
)

$dataPath = Join-Path $env:LOCALAPPDATA "VSModToolkit\sandbox\client-data-122"
$sourceSettings = Join-Path $env:LOCALAPPDATA "VSModToolkit\sandbox\client-data\clientsettings.json"
$targetSettings = Join-Path $dataPath "clientsettings.json"

if (Test-Path $sourceSettings) {
    New-Item -ItemType Directory -Path $dataPath -Force | Out-Null
    Copy-Item -Path $sourceSettings -Destination $targetSettings -Force
    Write-Host "Copied clientsettings.json to $dataPath" -ForegroundColor Cyan
}

& (Join-Path $PSScriptRoot "runmoddedgame.ps1") `
    -GameExe "L:\Vintage Story\Vintagestory1.22\Vintagestory.exe" `
    -DataPath $dataPath `
    -SkipBuild:$SkipBuild `
    -NoWait:$NoWait
