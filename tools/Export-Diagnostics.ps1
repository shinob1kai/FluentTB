<# Opt-in local report. Does not capture titles, media, device names, logs or credentials. #>
[CmdletBinding()]
param([Parameter(Mandatory)][string]$OutputPath)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
[xml]$props = Get-Content "$root/Directory.Build.props"
$edition = (Get-Content "$root/edition.json" -Raw | ConvertFrom-Json).Edition
$watch = [Diagnostics.Stopwatch]::StartNew()
if (!('FluentTBDiagnosticNative' -as [type])) {
Add-Type @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
public static class FluentTBDiagnosticNative {
 [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; }
 [StructLayout(LayoutKind.Sequential)] struct MonitorInfo { public int Size; public Rect Bounds, Work; public uint Flags; }
 delegate bool Callback(IntPtr monitor, IntPtr dc, ref Rect rect, IntPtr data);
 [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, Callback callback, IntPtr data);
 [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
 [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint x, out uint y);
 [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
 public sealed class Display { public Rect Bounds, Work; public bool Primary; public uint DpiX, DpiY; }
 public static Display[] Read() {
  var result = new List<Display>();
  var previous = SetThreadDpiAwarenessContext(new IntPtr(-4));
  try {
   EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr monitor, IntPtr dc, ref Rect rect, IntPtr data) => {
    var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
    if (GetMonitorInfo(monitor, ref info)) {
     uint x, y; GetDpiForMonitor(monitor, 0, out x, out y);
     result.Add(new Display { Bounds=info.Bounds, Work=info.Work, Primary=(info.Flags & 1)!=0, DpiX=x, DpiY=y });
    }
    return true;
   }, IntPtr.Zero);
  } finally { if (previous != IntPtr.Zero) SetThreadDpiAwarenessContext(previous); }
  return result.ToArray();
 }
}
'@
}
$os = Get-ItemProperty 'HKLM:/SOFTWARE/Microsoft/Windows NT/CurrentVersion'
$alignment = Get-ItemPropertyValue 'HKCU:/Software/Microsoft/Windows/CurrentVersion/Explorer/Advanced' -Name TaskbarAl -ErrorAction SilentlyContinue
$report = [ordered]@{
 Schema = 1; Edition = $edition; SourceVersion = $props.Project.PropertyGroup.Version
 Windows = [ordered]@{ Version=$os.DisplayVersion; Build=$os.CurrentBuildNumber; Revision=$os.UBR }
 OSArchitecture = [Runtime.InteropServices.RuntimeInformation]::OSArchitecture.ToString()
 Alignment = $(if ($null -eq $alignment) { 'Default' } elseif ($alignment -eq 1) { 'Centered' } else { 'Left' })
 Displays = @([FluentTBDiagnosticNative]::Read())
 Settings = [ordered]@{}; Errors = @()
}
$local = [Environment]::GetFolderPath('LocalApplicationData')
$roaming = [Environment]::GetFolderPath('ApplicationData')
foreach ($area in @(@('Local', $local), @('Roaming', $roaming))) {
 $path = Join-Path $area[1] 'FluentTB/fluent-tb.json'
 if (!(Test-Path -LiteralPath $path)) { continue }
 try {
  $settings = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
  $selected = [ordered]@{}
  foreach ($key in 'TaskbarShapeEnabled','IsDynamic','MarginBasic','MarginTop','MarginBottom','MarginLeft','MarginRight','CornerRadius','ShowTray','ShowClock','ShowWidgets','FillOnMaximise','FillOnTaskSwitch','CompositionCompat') {
   $value = $settings.$key
   if ($value -is [bool] -or $value -is [ValueType]) { $selected[$key] = $value }
  }
  $report.Settings[$area[0]] = $selected
 } catch { $report.Errors += "Taskbar settings: $($_.Exception.GetType().Name)" }
}
if ($edition -eq 'Dev') {
 $path = Join-Path $roaming 'FluentTB/flyouts.xml'
 if (Test-Path -LiteralPath $path) {
  try {
   [xml]$settings = Get-Content -LiteralPath $path -Raw
   $selected = [ordered]@{}
   foreach ($key in 'TaskbarWidgetEnabled','TaskbarWidgetSelectedMonitor','TaskbarWidgetPosition','TaskbarWidgetFollowAlignment','TaskbarWidgetManualPadding','TaskbarVisualizerEnabled') {
    $value = $settings.DocumentElement.$key
    if ("$value" -match '^(true|false|-?\d+)$') { $selected[$key] = "$value" }
   }
   $report.Settings['Widget'] = $selected
  } catch { $report.Errors += "Widget settings: $($_.Exception.GetType().Name)" }
 }
}
$report['CollectionMilliseconds'] = $watch.ElapsedMilliseconds
$destination = [IO.Path]::GetFullPath($OutputPath)
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destination)) | Out-Null
# Do not overwrite an existing report without the caller choosing a new name.
$stream = [IO.File]::Open($destination, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write)
try {
 $writer = [IO.StreamWriter]::new($stream)
 try { $writer.Write(($report | ConvertTo-Json -Depth 8)) } finally { $writer.Dispose() }
} finally { $stream.Dispose() }
Write-Output $destination
