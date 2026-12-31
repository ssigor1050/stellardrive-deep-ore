# Collects what a bug report needs into one file: the MelonLoader log, the mods
# in the folder, and the Deep Ore version that was actually loaded.
# Usage: powershell -ExecutionPolicy Bypass -File tools\log.ps1
#        powershell -ExecutionPolicy Bypass -File tools\log.ps1 -Game "D:\path\to\game"

param(
    [string]$Game = "D:\SteamLibrary\steamapps\common\StellarDrive Demo"
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $Game)) {
    Write-Host "The game folder was not found: $Game" -ForegroundColor Red
    Write-Host "Pass the right one with -Game 'D:\...\StellarDrive Demo'"
    exit 1
}

$out = Join-Path ([Environment]::GetFolderPath("Desktop")) "stellardrive-report.txt"
$lines = New-Object System.Collections.Generic.List[string]

$lines.Add("game: $Game")
$lines.Add("taken: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')")
$lines.Add("")

$mods = Join-Path $Game "Mods"
$lines.Add("mods in the folder:")
if (Test-Path $mods) {
    Get-ChildItem $mods -Filter *.dll | Sort-Object Name | ForEach-Object {
        $lines.Add(("  {0}  {1} bytes  {2}" -f $_.Name, $_.Length, $_.LastWriteTime.ToString("yyyy-MM-dd HH:mm")))
    }
} else {
    $lines.Add("  (no Mods folder)")
}
$lines.Add("")

$logs = @()
$melon = Join-Path $Game "MelonLoader"
if (Test-Path $melon) {
    $logs = Get-ChildItem $melon -Filter *.log -Recurse | Sort-Object LastWriteTime -Descending | Select-Object -First 1
}
if (-not $logs) {
    $lines.Add("no MelonLoader log found under " + $melon)
} else {
    $lines.Add("log: $($logs.FullName)  ($($logs.LastWriteTime))")
    $lines.Add("")
    $lines.AddRange([string[]](Get-Content $logs.FullName))
}

Set-Content -Path $out -Value $lines -Encoding UTF8
Write-Host "Written to $out" -ForegroundColor Green
Write-Host "Send that file, or paste the last part of it."
