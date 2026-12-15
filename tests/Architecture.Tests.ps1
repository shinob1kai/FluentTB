param([Parameter(Mandatory)][string]$PublishDirectory, [ValidateSet('x64','arm64')][string]$Architecture='x64')
$ErrorActionPreference = 'Stop'
$expected = if ($Architecture -eq 'arm64') { 'Arm64' } else { 'Amd64' }
$count=0
foreach ($file in Get-ChildItem $PublishDirectory -Recurse -File | Where-Object Extension -in '.dll','.exe') {
 $stream = [IO.File]::OpenRead($file.FullName)
 try {
  $pe = [System.Reflection.PortableExecutable.PEReader]::new($stream)
  try {
   $headers=$pe.PEHeaders
   $managedAnyCpu = $null -ne $headers.CorHeader -and ([int]$headers.CorHeader.Flags -band 1) -ne 0 -and ([int]$headers.CorHeader.Flags -band 2) -eq 0 -and $headers.CoffHeader.Machine.ToString() -eq 'I386'
   if (!$managedAnyCpu -and $headers.CoffHeader.Machine.ToString() -ne $expected) { throw "Wrong architecture: $($file.Name) [$($headers.CoffHeader.Machine)]" }
   $count++
  } finally { $pe.Dispose() }
 } finally { $stream.Dispose() }
}
foreach ($name in 'FluentTB.exe','coreclr.dll','wpfgfx_cor3.dll') { if (!(Test-Path (Join-Path $PublishDirectory $name))) { throw "Missing runtime component: $name" } }
Write-Output "PASS: $count published PE files are $Architecture or architecture-independent IL."
