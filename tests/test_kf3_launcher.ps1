# Tests of src/KF3VR/Launch-KF3VR.ps1 without the game or a headset: powershell -File tests/test_kf3_launcher.ps1
$ErrorActionPreference = 'Stop'
$passed = 0
function Check([bool]$Ok, [string]$What) { if (-not $Ok) { throw "FAILED: $What" }; $script:passed++ }
function Refused([scriptblock]$Code) { try { $null = & $Code; return '' } catch [OperationCanceledException] { return $_.Exception.Message } }

$source = Join-Path $PSScriptRoot '..\src\KF3VR\Launch-KF3VR.ps1'
$base = Join-Path ([IO.Path]::GetTempPath()) ('kf3-launcher-' + [guid]::NewGuid().ToString('N'))
# Characters that break careless quoting in PowerShell or cmd.
$game = Join-Path $base "Player's [Night] & 100%TEMP% ^fall!"
$mod = Join-Path $game 'KF3VR'
$oldLocal = $env:LOCALAPPDATA
try {
    $bin = Join-Path $game 'Nightfall\Binaries\Win64'
    foreach ($folder in $mod, "$mod\TrilexVest", "$bin\D3D12", "$game\Engine\Deep", "$game\Nightfall\Content\Paks", "$game\Nightfall\Plugins", "$game\EasyAntiCheat") { $null = [IO.Directory]::CreateDirectory($folder) }
    $files = @{ "$bin\NightfallClient-Win64-Shipping.exe" = 'game'; "$bin\tbb.dll" = 'tbb'; "$bin\version.dll" = 'foreign'; "$bin\D3D12\D3D12Core.dll" = 'core'
        "$game\Engine\Deep\e.bin" = 'engine'; "$game\Nightfall\Content\Paks\a.pak" = 'pak'; "$game\Nightfall\Manifest.txt" = 'manifest'; "$game\start_protected_game.exe" = 'eac'
        "$mod\TrilexVest\bhaptics_library.dll" = 'sdk'; "$mod\kf3vr.dll" = 'mod'; "$mod\openxr_loader.dll" = 'loader'; "$mod\kf3vr_headset_probe.exe" = 'probe'; "$mod\kf3vr_buttons.ini" = 'b' }
    foreach ($entry in $files.GetEnumerator()) { [IO.File]::WriteAllText($entry.Key, $entry.Value) }
    [IO.File]::WriteAllText("$mod\kf3vr_settings.ini", "turn = step # x`nresolution = 100`nanti_aliasing = dlaa`ndlss_model = good`nshadows = reduced`nsharpness = 0`nfoveation          = off     # off, fixed, gaze`nfoveation_strength = medium`nrender_scale       = 50      # percent`nframe_generation   = auto    # off, auto`n")
    [IO.File]::Copy($source, "$mod\Launch-KF3VR.ps1")
    $env:LOCALAPPDATA = Join-Path $base 'local'
    Set-Location -LiteralPath $mod
    . .\Launch-KF3VR.ps1
    $console = [Console]::Out; $written = New-Object IO.StringWriter
    [Console]::SetOut($written)
    try { Say 'No {0} headset' } finally { [Console]::SetOut($console) }
    Check ($written.ToString() -match '^\d\d:\d\d:\d\d  No \{0\} headset\r?\n$') 'a sentence comes with its time'
    $said = New-Object Collections.Generic.List[string]
    function Say([string]$Text) { $said.Add($Text) }
    function Stock { ($files.Keys | Sort-Object | ForEach-Object { "$_=$([IO.File]::ReadAllText($_))" }) -join '|' }
    $stock = Stock

    # The game's folder of links: complete, with the mod in it, and gone afterwards without a trace in the game.
    $exe = New-Session
    $made = [IO.Path]::GetDirectoryName($exe)
    Check ([IO.File]::ReadAllText($exe) -eq 'game') 'the game is in the session'
    Check ([IO.File]::ReadAllText("$made\bhaptics_library.dll") -eq 'sdk' -and ![IO.File]::Exists("$bin\bhaptics_library.dll")) 'vest runtime only in the session'
    Check ([IO.File]::ReadAllText("$made\version.dll") -eq 'mod' -and [IO.File]::ReadAllText("$made\openxr_loader.dll") -eq 'loader') 'the mod is in the session, under the name Windows loads'
    Check ([IO.File]::ReadAllText("$made\D3D12\D3D12Core.dll") -eq 'core' -and [IO.File]::ReadAllText("$Session\Engine\Deep\e.bin") -eq 'engine' -and [IO.File]::ReadAllText("$Session\Nightfall\Content\Paks\a.pak") -eq 'pak') 'folders are linked'
    Check (-not [IO.File]::Exists("$Session\start_protected_game.exe") -and -not [IO.Directory]::Exists("$Session\EasyAntiCheat")) 'nothing of Easy Anti-Cheat is in the session'
    Check ((Stock) -eq $stock) 'the game is unchanged while the session exists'
    [IO.File]::WriteAllText("$made\crash.log", 'left over')
    Check (Clear-Session) 'the session goes away'
    Check (-not [IO.Directory]::Exists($Session) -and (Stock) -eq $stock) 'the game is unchanged after the session'
    Check (Clear-Session) 'no session is fine too'
    $null = [IO.Directory]::CreateDirectory($Session); New-Link '/J' "$Session\Half" "$game\Engine"
    Check ((Clear-Session) -and (Stock) -eq $stock) 'a half made session goes away'

    # Which headset, and through what.
    $script:running = @(); $script:answers = @{}; $script:asked = New-Object Collections.Generic.List[string]
    function Get-ProcessNames { $script:running }
    function Invoke-Probe([string]$Manifest) { $script:asked.Add($Manifest); if ($script:answers[$Manifest]) { [pscustomobject]$script:answers[$Manifest] } }
    function Start-Sleep { param([int]$Seconds, [int]$Milliseconds) if ($script:onSleep) { & $script:onSleep } }
    $onSleep = $null
    $vrsettings = Join-Path $base 'steamvr.vrsettings'
    [IO.File]::WriteAllText($vrsettings, '{ "LastKnown" : { "ActualHMDDriver" : "playstation_vr2", "HMDModel" : "PS VR2" } }')
    $paths = @{ SteamVR = 'S'; VirtualDesktop = 'V'; SteamVrSettings = $vrsettings; Toolkit = '' }
    $quest = @{ code = 'ok'; system = 'Meta Quest 3' }; $sony = @{ code = 'ok'; system = 'SteamVR/OpenXR : playstation_vr2' }
    $none = @{ code = 'no_headset'; system = '' }

    $script:running = 'steam', 'VirtualDesktop.Streamer'; $script:answers = @{ V = $quest }
    $found = Find-Headset $paths 0
    Check ($found.Kind -eq 'quest3' -and $found.Via -eq 'Virtual Desktop' -and $found.Manifest -eq 'V' -and -not $asked.Contains('S')) 'Quest 3 through Virtual Desktop, SteamVR is not woken'
    $script:running = 'steam', 'vrserver', 'VirtualDesktop.Streamer'; $script:answers = @{ S = $sony; V = $quest }
    $found = Find-Headset $paths 0
    Check ($found.Kind -eq 'psvr2' -and $found.Via -eq 'SteamVR' -and $found.Manifest -eq 'S') 'PS VR2 through SteamVR'
    $script:answers = @{ S = @{ code = 'ok'; system = 'SteamVR/OpenXR : lighthouse' } }
    Check ((Find-Headset $paths 0).Kind -eq 'psvr2') 'PS VR2 by the model when the driver has another name'
    [IO.File]::WriteAllText($vrsettings, '{ "LastKnown" : { "HMDModel" : "Index" } }')
    $found = Find-Headset $paths 0
    Check ($found.Kind -eq '' -and $found.Name -eq 'Index') 'an unknown headset is named and not refused'
    [IO.File]::WriteAllText($vrsettings, '{ "LastKnown" : { "HMDModel" : "Meta Quest 3" } }')
    $script:answers = @{ S = @{ code = 'ok'; system = 'SteamVR/OpenXR : vrlink' } }
    $found = Find-Headset $paths 0
    Check ($found.Kind -eq 'quest3' -and $found.Via -eq 'SteamVR') 'Quest 3 through SteamVR'

    $script:running = 'vrserver', 'VirtualDesktop.Streamer'; $script:answers = @{ S = $sony; V = $quest }
    Check ((Find-Headset $paths 0).Kind -eq 'psvr2') 'PS VR2 worn while a Quest is connected'
    $script:answers = @{ S = $none; V = $quest }
    Check ((Find-Headset $paths 0).Via -eq 'Virtual Desktop') 'SteamVR without its headset does not hide the Quest'
    $script:answers = @{ S = @{ code = 'ok'; system = 'SteamVR/OpenXR : oculus' }; V = $none }
    Check ((Find-Headset $paths 0).Via -eq 'SteamVR' -and ($said -match 'Close SteamVR').Count -eq 0) 'idle Streamer never asks the player to close SteamVR'
    $script:answers = @{ S = @{ code = 'ok'; system = 'SteamVR/OpenXR : oculus' }; V = $quest }
    $script:onSleep = { $script:running = , 'VirtualDesktop.Streamer' }
    Check ((Find-Headset $paths 0).Via -eq 'Virtual Desktop' -and ($said -match 'Close SteamVR').Count -eq 1) 'the Quest changes to Virtual Desktop when SteamVR closes'
    $script:running = 'vrserver', 'VirtualDesktop.Streamer'; $script:onSleep = { Set-Variable leave (Get-Date).AddSeconds(-1) -Scope 1 }
    Check ((Find-Headset $paths 0).Via -eq 'SteamVR') 'and uses SteamVR when that stays open'

    $script:onSleep = $null; $script:running = , 'steam'
    Check ((Refused { Find-Headset $paths 0 }) -match 'No headset found') 'nothing there is refused with a sentence'
    $said.Clear(); $script:onSleep = { $script:running = , 'VirtualDesktop.Streamer' }; $script:answers = @{ V = $quest }
    Check ((Find-Headset $paths 60).Kind -eq 'quest3' -and $said[0] -match 'No headset yet') 'a headset that connects later is found'
    $script:onSleep = $null; $script:running = , 'VirtualDesktop.Streamer'; $script:answers = @{ V = @{ code = 'wrong_gpu' } }
    Check ((Refused { Find-Headset $paths 60 }) -match 'another graphics card') 'waiting is no answer to the wrong graphics card'
    $script:answers = @{}
    Check ((Refused { Find-Headset $paths 0 }) -match 'No headset found') 'a probe without an answer'

    # Settings: one file per headset, written once.
    $quest = [IO.File]::ReadAllText((Get-SettingsFile 'quest3')); $sony = [IO.File]::ReadAllText((Get-SettingsFile 'psvr2'))
    Check ($quest -match '(?m)^foveation\s+= fixed ' -and $quest -match '(?m)^frame_generation\s+= off ' -and $quest -match '(?m)^render_scale\s+= 50 ' -and $quest -match 'foveation_strength = medium') 'settings for Quest 3'
    Check ($sony -match '(?m)^foveation\s+= gaze ' -and $sony -match '(?m)^render_scale\s+= 34 ') 'settings for PS VR2'
    [IO.File]::WriteAllText((Get-SettingsFile 'quest3'), $quest.Replace('turn = step', 'turn = smooth'))
    $fine = [IO.File]::ReadAllText((Get-SettingsFile 'quest3' $true))
    $fineSony = [IO.File]::ReadAllText((Get-SettingsFile 'psvr2' $true))
    Check ($fine -match 'render_scale\s+= 54 ' -and $fine -match 'sharpness = 15' -and $fine -match 'turn = smooth') 'Quest clarity preserves turning'
    Check ($fineSony -match 'render_scale\s+= 34 ' -and $fineSony -match 'sharpness = 15' -and $fineSony -match 'foveation_strength = weak') 'PS VR2 clarity'
    Check ([IO.File]::ReadAllText((Get-SettingsFile 'quest3')) -eq $quest.Replace('turn = step', 'turn = smooth')) 'normal profile untouched'
    [IO.File]::WriteAllText((Get-SettingsFile 'quest3' $true), 'custom')
    Check ([IO.File]::ReadAllText((Get-SettingsFile 'quest3' $true)) -eq 'custom') 'clarity profile persists'
    [IO.File]::WriteAllText((Get-SettingsFile 'quest3'), 'mine')
    Check ([IO.File]::ReadAllText((Get-SettingsFile 'quest3')) -eq 'mine') 'the player''s settings stay'

    # The player's own buttons go first, a forgotten copy of an older layout does not.
    $mine = Join-Path $PlayerFolder 'kf3vr_buttons.ini'
    Check ((Get-ButtonsFile) -eq "$mod\kf3vr_buttons.ini") 'the buttons of the mod'
    [IO.File]::WriteAllText($mine, "a = jump`r`n"); $said.Clear()
    Check ((Get-ButtonsFile) -eq $mine -and $said[0] -match 'own buttons') 'the player''s own buttons'
    $FormerButtons += (Get-FileHash -Algorithm SHA256 -InputStream ([IO.MemoryStream]::new([Text.Encoding]::ASCII.GetBytes("a = jump`n")))).Hash; $said.Clear()
    Check ((Get-ButtonsFile) -eq "$mod\kf3vr_buttons.ini" -and $said[0] -match 'older layout' -and [IO.File]::ReadAllText($mine) -eq "a = jump`r`n") 'an unchanged copy of an older layout is skipped and stays'

    # The runtime is chosen for this process, and nothing of a test gets through.
    $env:KF3VR_RHI_SPREAD = '0'; $env:KF3VR_MASK = 'sim'; $env:KF3VR_RHI_RANK = '1'
    $env:KF3VR_CVARS = 'x'; $env:XR_API_LAYER_PATH = 'x'
    Set-Runtime 'C:\a\steamxr_win64.json'
    Check ($env:KF3VR_RHI_SPREAD -eq '1' -and $env:KF3VR_RHI_LEAN -eq '1' -and !$env:KF3VR_MASK -and !$env:KF3VR_RHI_RANK) 'SteamVR CPU defaults without experimental flags'
    Check (-not $env:KF3VR_CVARS -and -not $env:XR_API_LAYER_PATH -and $env:XR_RUNTIME_JSON -eq 'C:\a\steamxr_win64.json' -and $env:DISABLE_XR_APILAYER_VIRTUALDESKTOP_OCULUS_COMPATIBILITY -eq '1') 'the environment for SteamVR'
    Set-Runtime 'C:\b\virtualdesktop-openxr.json'
    Check ($env:KF3VR_RHI_SPREAD -eq '1' -and $env:KF3VR_RHI_LEAN -eq '1') 'Virtual Desktop CPU defaults'
    Check (-not $env:DISABLE_XR_APILAYER_VIRTUALDESKTOP_OCULUS_COMPATIBILITY) 'the environment for Virtual Desktop'

    # Easy Anti-Cheat, Steam and a running game are reasons not to start.
    function Get-Service { param($Name, $ErrorAction) }
    $script:onSleep = $null
    $script:running = , 'x'; Check ((Refused { Assert-Programs }) -match 'Steam is not running') 'Steam'
    $script:running = 'steam', 'NightfallClient-Win64-Shipping'; Check ((Refused { Assert-Programs }) -match 'already running') 'the game runs'
    $script:running = 'steam', 'start_protected_game'; Check ((Refused { Assert-Programs }) -match 'Anti-Cheat is still active') 'the protected start runs'
    function Get-Service { param($Name, $ErrorAction) [pscustomobject]@{ Name = 'EasyAntiCheat_EOS'; Status = 'Running' } }
    $script:running = , 'steam'; Check ((Refused { Assert-Programs }) -match 'Anti-Cheat is still active') 'the service runs'
    function Get-Service { param($Name, $ErrorAction) [pscustomobject]@{ Name = 'EasyAntiCheat_EOS'; Status = 'Stopped' } }
    Check ((Refused { Assert-Programs }) -eq '') 'a clean PC'
    Check ((Refused { Assert-Files }) -match 'has been updated') 'another build of the game'

    # The log of the mod, written while it is read.
    $log = Join-Path $base 'kf3-native-1.log'
    $reader = New-Reader $log
    Read-Log $reader; Check (-not $reader.Seen) 'no log yet'
    $said.Clear()
    [IO.File]::WriteAllText($log, "[1] Offline guard: clear, no Easy Anti-Cheat process`n[1] Headset: code=ok runtime=x`n[1] Headset: code=no_contr")
    Read-Log $reader; Check ($reader.Seen -and $said.Count -eq 1 -and -not $reader.Blocked -and $reader.Codes[0] -eq 'ok') 'a line counts when it is complete'
    [IO.File]::AppendAllText($log, "ollers`n[1] Armory views: NF_TitleSplashView_WDGT_C, dialogs 0`n[1] Pad buttons=0x0000 lt=0`n")
    Read-Log $reader; Check ($said[1] -match 'No controllers' -and $null -eq $reader.Pressed) 'the title page before a button'
    [IO.File]::AppendAllText($log, "[1] Pad buttons=0x1000 lt=0`n"); Read-Log $reader
    $HangSeconds = 0; [Threading.Thread]::Sleep(20)
    Check (Test-Hang $reader) 'a start that hangs after the button'
    [IO.File]::AppendAllText($log, "[1] Armory views: NF_MainMenu, dialogs 0`n"); Read-Log $reader
    Check (-not (Test-Hang $reader)) 'the main menu ends the wait'
    # Leaving: what the log said when the game failed on its way out on a Quest 3, and what is not leaving.
    Check (-not (Test-Leaving $reader) -and -not $reader.Closing) 'the main menu is not leaving'
    [IO.File]::AppendAllText($log, "[1] Armory views: NF_MainMenu, dialogs 1`n"); Read-Log $reader; Check (Test-Leaving $reader) 'the question about leaving'
    [IO.File]::AppendAllText($log, "[1] Armory views: NF_MainMenu, dialogs 0`n[1] VideoMemory now used=1`n"); Read-Log $reader
    Check ((Test-Leaving $reader) -and -not $reader.Closing) 'the answer to it'
    [IO.File]::AppendAllText($log, "[1] NGX release feature=1 after 1035 calls`n[1] NGX release feature=2 after 1035 calls`n"); Read-Log $reader; Check $reader.Closing 'the game closes'
    [IO.File]::AppendAllText($log, "[1] DLSS window off: eye=left`n[1] FrameTimes n=120 us=1`n"); Read-Log $reader; Check (-not $reader.Closing) 'only other image settings'
    [IO.File]::AppendAllText($log, "[1] Headset: the game is leaving, session closed after 12 ms`n"); Read-Log $reader; Check ($reader.Closing -and $reader.Codes.Count -eq 2) 'the mod says that the game closes'; $reader.Closing = $false
    $LeavingSeconds = 0; Check (-not (Test-Leaving $reader)) 'an answer long ago'; $LeavingSeconds = 20
    [IO.File]::AppendAllText($log, "[1] Armory views: NF_MainMenu, dialogs 1`n[1] Armory views: NF_HUDView, dialogs 0`n"); Read-Log $reader; Check (-not (Test-Leaving $reader)) 'a question before a mission'
    [IO.File]::AppendAllText($log, "[1] Offline guard: BLOCKED, server connection. The mod stays inert.`n[1] GpuCrash: DEVICE LOST`n[1] Headset: code=quit x`n"); Read-Log $reader
    Check ($reader.Blocked -and $reader.Lost -and $reader.Codes[-1] -eq 'quit' -and ($said -match 'not a clean offline solo game: server connection').Count -eq 1) 'online play, a lost card and leaving'
    "PASS $passed checks of the KF3 VR launcher"
} finally {
    Set-Location $PSScriptRoot
    $env:LOCALAPPDATA = $oldLocal
    if ([IO.Directory]::Exists($base)) {
        if (Test-Path function:Remove-Session) { Remove-Session $base } # knows links
    }
}
