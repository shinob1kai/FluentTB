$ErrorActionPreference = 'Stop'
$keys = 'FtbBatteryProfile','FtbBatteryProfileHelp','FtbDiagnostics','FtbDiagnosticsHelp','FtbRefresh','FtbRecover','FtbExportReport','FtbAdaptiveWidget','FtbAdaptiveHelp'
$files = @(Get-ChildItem "$PSScriptRoot/../src/FluentTB.Desktop/Resources/Localization/Dictionary-*.xaml")
if ($files.Count -ne 29) { throw 'Expected all 29 offered languages.' }
foreach ($file in $files) {
    [xml]$document = [IO.File]::ReadAllText($file.FullName)
    foreach ($key in $keys) {
        $matches = @($document.DocumentElement.ChildNodes | Where-Object { $_ -is [System.Xml.XmlElement] -and $_.GetAttribute('Key', 'http://schemas.microsoft.com/winfx/2006/xaml') -eq $key })
        if ($matches.Count -ne 1 -or [string]::IsNullOrWhiteSpace($matches[0].InnerText)) { throw "$($file.Name): invalid $key" }
    }
}
Write-Output "PASS: $($keys.Count) new feature strings in $($files.Count) languages."
