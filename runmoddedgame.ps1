[CmdletBinding()]
param(
    [string]$GameExe = "L:\Vintage Story\VintagestoryPre1.23.0\Vintagestory.exe",
    [string]$DataPath = (Join-Path $env:LOCALAPPDATA "VSModToolkit\sandbox\client-data"),
    [string]$ModPath = (Join-Path $PSScriptRoot "bin\Debug"),
    [switch]$SkipBuild,
    [switch]$NoWait
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $GameExe)) {
    throw "Vintage Story executable not found: $GameExe"
}

if (-not $SkipBuild) {
    $csproj = Join-Path $PSScriptRoot "FlamingArrow.csproj"
    Write-Host "Building FlamingArrow (Debug)..." -ForegroundColor Cyan
    & dotnet build $csproj -c Debug
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet build failed with exit code $LASTEXITCODE"
    }
}

if (-not (Test-Path $ModPath)) {
    throw "Mod folder not found: $ModPath"
}

if (-not (Test-Path $DataPath)) {
    New-Item -ItemType Directory -Path $DataPath -Force | Out-Null
}

$stagedRoot = Join-Path $PSScriptRoot "temp\dev-mods"
$stagedMod = Join-Path $stagedRoot "flamingarrow"
if (Test-Path $stagedMod) {
    Remove-Item -Path $stagedMod -Recurse -Force
}
New-Item -ItemType Directory -Path $stagedMod -Force | Out-Null
Copy-Item -Path (Join-Path $ModPath "*") -Destination $stagedMod -Recurse -Force

$argsList = @(
    "--dataPath=`"$DataPath`"",
    "--addModPath=`"$stagedRoot`""
)

Write-Host "Note: LLM debug sessions ran with keepWorld=false (ephemeral), so they are not persisted in Saves/." -ForegroundColor Yellow
Write-Host "Launching Vintage Story:" -ForegroundColor Green
Write-Host "  Exe:     $GameExe"
Write-Host "  Data:    $DataPath"
Write-Host "  ModPath: $stagedRoot (staged from $ModPath)"

if ($NoWait) {
    Start-Process -FilePath $GameExe -ArgumentList $argsList
} else {
    Start-Process -FilePath $GameExe -ArgumentList $argsList -Wait
}
