# Read-only fallback when FluentTB cannot start. Does not load application DLLs.
param([Parameter(Mandatory)][string]$Directory)
$ErrorActionPreference = 'Stop'
$directoryPath = (Resolve-Path -LiteralPath $Directory).Path
$entries = @(Get-Content -LiteralPath (Join-Path $directoryPath 'installation-files.json') -Raw | ConvertFrom-Json)
if ($entries.Count -eq 0 -or $entries.Count -gt 4096) { throw 'Invalid installation inventory.' }
$problems = 0
foreach ($entry in $entries) {
    if (!$entry.Path -or [IO.Path]::IsPathRooted($entry.Path) -or [IO.Path]::GetFileName($entry.Path) -ne $entry.Path -or $entry.Path -in '.', '..') {
        throw 'Invalid inventory path.'
    }
    $file = Join-Path $directoryPath $entry.Path
    if (!(Test-Path -LiteralPath $file -PathType Leaf)) { Write-Output "Missing: $($entry.Path)"; $problems++; continue }
    if ((Get-Item -LiteralPath $file).Attributes -band [IO.FileAttributes]::ReparsePoint) { Write-Output "Redirected: $($entry.Path)"; $problems++; continue }
    if ((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $entry.SHA256) { Write-Output "Changed: $($entry.Path)"; $problems++ }
}
if ($problems) { throw "$problems installation file(s) missing or different. Reinstall the matching FluentTB edition and architecture." }
Write-Output "PASS: $($entries.Count) installed files match the build inventory."
