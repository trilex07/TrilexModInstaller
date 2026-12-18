# Windows x64, .NET Framework 4.x. No game installation or administrator privileges needed.
$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot ('../../artifacts/native-test-' + [Guid]::NewGuid().ToString('N'))
$player = Join-Path $root 'player'
New-Item -ItemType Directory -Path $player | Out-Null
$root = (Resolve-Path $root).Path
$player = (Resolve-Path $player).Path
$csc = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$flags = @('/nologo','/platform:x64','/optimize+','/warnaserror+','/r:System.Windows.Forms.dll','/r:System.Drawing.dll')
$exe = Join-Path $player 'BL3VR-Native-Test.exe'
$driver = Join-Path $root 'Smoke.exe'
& $csc @flags /target:winexe "/out:$exe" (Join-Path $PSScriptRoot 'Setup.cs')
if ($LASTEXITCODE) { throw 'Setup build failed' }
& $csc @flags /target:exe "/out:$driver" (Join-Path $PSScriptRoot 'Smoke.cs')
if ($LASTEXITCODE) { throw 'Smoke build failed' }
$inputProfile = @'
[Experimental]
ObservePresent=1
XrFrameGen=1
XrHalfRate=2
XrFrameGenBackend=1
XrHsfgAdaptiveMult=2
XrOptProfile=0
ShoulderGrenadeModel=1
ShoulderGrenadeControls=1
XrEyeWidth=2450
XrUpscale=77
XrDlssMode=3
XrFoveatedDLAA=0
XrFoveatedDLAAArea=42
FoveatedRendering=1
FoveatedRadius=40
[OpenXR]
Loader=X:\fixture\openxr_loader.dll
AdaptiveTriggerLoader=X:\fixture\triggers.dll
'@
$expectedProfile = @'
[Experimental]
ObservePresent=1
XrFrameGen=0
XrHalfRate=0
XrFrameGenBackend=2
XrHsfgAdaptiveMult=0
XrOptProfile=3
ShoulderGrenadeModel=0
ShoulderGrenadeControls=1
XrEyeWidth=2450
XrUpscale=0
XrDlssMode=1
XrFoveatedDLAA=1
XrFoveatedDLAAArea=20
FoveatedRendering=2
FoveatedRadius=20
[OpenXR]
Loader=X:\fixture\openxr_loader.dll
AdaptiveTriggerLoader=X:\fixture\triggers.dll
'@
$before = Join-Path $root 'before.ini'
$after = Join-Path $root 'expected.ini'
foreach ($encoding in @([Text.Encoding]::ASCII,[Text.Encoding]::UTF8,[Text.Encoding]::Unicode)) {
    [IO.File]::WriteAllText($before,$inputProfile,$encoding)
    [IO.File]::WriteAllText($after,$expectedProfile,$encoding)
    & $driver $exe (Join-Path $root $encoding.WebName) $before $after
    if ($LASTEXITCODE) { throw 'Profile transaction smoke test failed' }
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'README.txt') -Destination $player
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = Join-Path $root 'BL3VR-Native-Test.zip'
[IO.Compression.ZipFile]::CreateFromDirectory($player,$archive)
Get-FileHash -LiteralPath $exe,$archive | Format-List Path,Hash
