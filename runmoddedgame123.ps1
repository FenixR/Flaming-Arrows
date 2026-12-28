[CmdletBinding()]
param(
    [switch]$SkipBuild,
    [switch]$NoWait
)

& (Join-Path $PSScriptRoot "runmoddedgame.ps1") `
    -GameExe "L:\Vintage Story\VintagestoryPre1.23.0\Vintagestory.exe" `
    -DataPath (Join-Path $env:LOCALAPPDATA "VSModToolkit\sandbox\client-data") `
    -SkipBuild:$SkipBuild `
    -NoWait:$NoWait
