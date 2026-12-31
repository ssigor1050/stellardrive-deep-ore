# One test cycle: put the mod in, start the game, and print what Deep Ore says
# while you load a world. Nothing is copied anywhere; it only reads the log.
#
#   powershell -ExecutionPolicy Bypass -File tools\test-cycle.ps1
#   powershell -ExecutionPolicy Bypass -File tools\test-cycle.ps1 -Dll ..\DeepOre.dll
#   powershell -ExecutionPolicy Bypass -File tools\test-cycle.ps1 -Game "D:\...\StellarDrive Demo"

param(
    [string]$Game = "D:\SteamLibrary\steamapps\common\StellarDrive Demo",
    [string]$Dll = "",
    [int]$Minutes = 6
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $Game)) {
    Write-Host "The game folder was not found: $Game" -ForegroundColor Red
    exit 1
}

$mods = Join-Path $Game "Mods"
Get-ChildItem $mods -Filter "DeepOre (*).dll" -ErrorAction SilentlyContinue | ForEach-Object {
    Write-Host "removing the duplicate $($_.Name)"
    Remove-Item $_.FullName -Force
}

if ($Dll) {
    if (-not (Test-Path $Dll)) { Write-Host "No such file: $Dll" -ForegroundColor Red; exit 1 }
    Copy-Item $Dll (Join-Path $mods "DeepOre.dll") -Force
    Write-Host "installed $Dll" -ForegroundColor Green
}

$log = Join-Path $Game "MelonLoader\Latest.log"
if (Test-Path $log) { Remove-Item $log -Force }

Write-Host "starting the game; load a world and watch this window" -ForegroundColor Green
Start-Process (Join-Path $Game "StellarDrive.exe") -WorkingDirectory $Game

$seen = 0
$deadline = (Get-Date).AddMinutes($Minutes)
$found = $false
while ((Get-Date) -lt $deadline) {
    Start-Sleep -Seconds 2
    if (-not (Test-Path $log)) { continue }
    try { $lines = @(Get-Content $log) } catch { continue }
    if ($lines.Count -le $seen) { continue }
    for ($i = $seen; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match "Deep_Ore|Deep Ore|Test bench") {
            Write-Host $lines[$i]
            if ($lines[$i] -match "Test bench") { $found = $true }
        }
    }
    $seen = $lines.Count
    if ($found) { break }
}

if ($found) {
    Write-Host ""
    Write-Host "The test bench answered. Copy the Test bench line, or run tools\log.ps1 for the whole log." -ForegroundColor Green
} else {
    Write-Host ""
    Write-Host "No Test bench line yet. If the game is still loading, run tools\log.ps1 to send the log anyway." -ForegroundColor Yellow
}
