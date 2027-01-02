<#
Killing Floor 3 VR. Finds the headset, then starts the game offline solo with the mod.

The game's own files are never changed. The game runs from KF3VR\session, a folder of links to the installed files plus the
two files of the mod, which exists only while you play. Easy Anti-Cheat is neither started, stopped nor changed: with it
active, or with any server connection, the mod switches itself off and this script closes the game.
The OpenXR runtime is chosen for this one start. The settings of Windows, SteamVR and Virtual Desktop stay as they are.

Exit code 0: played, 1: ended badly, 2: not started, with the reason in one sentence.
#>
[CmdletBinding()]
param(
    [ValidateSet('auto', 'quest3', 'psvr2')][string]$Headset = 'auto', # which starting settings to use, whatever headset is found
    [string]$RuntimeManifest = '',                                     # an OpenXR runtime to use without looking for one
    [switch]$Clarity,                                                  # separate image preset, preserves the normal profile
    [switch]$CheckOnly,                                                # check the files and look for the headset, start nothing
    [switch]$NoPause                                                   # do not wait for Enter after a problem
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$Root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$Session = Join-Path $PSScriptRoot 'session'
$PlayerFolder = Join-Path $env:LOCALAPPDATA 'KF3VR'
$Bin = 'Nightfall\Binaries\Win64'
$GameName = 'NightfallClient-Win64-Shipping'
$GameSha256 = '223A7B63B3F25333A8E6E010EC94D14AE85D4B710C29F557E8AFCF579B9AD62A' # Steam build 27276566
$ModFiles = @{ 'kf3vr.dll' = 'version.dll'; 'openxr_loader.dll' = 'openxr_loader.dll'; 'TrilexVest\bhaptics_library.dll' = 'bhaptics_library.dll' }
# SHA-256 of the button layouts that earlier versions brought, without carriage returns: 0.3.0 to 0.3.3, 0.3.4 and 0.3.5, 0.3.6 and 0.3.7
$FormerButtons = 'AFC583064007FEEF13027FA00D54BE4E63DB658CC0E75DEEFECCEE6F842A09E7',
    '6A10FA950B4B11A43181F73D8D768F739F48834336E1C87323C5D78478E4AE74', '184D1DECCD660E5DD12B6665D8543E38FFE5171E9FCE7F6AD645EA3C73BAFDF5'
$Browsers = 'chrome', 'msedge', 'firefox', 'brave', 'opera'
$HangSeconds = 40   # a start that works leaves the title page within 10
$LeavingSeconds = 20 # Windows can hold a failed game for some seconds to write its report
$Restarts = 3       # in a row
$KeptLogs = 10

# Million pixels per eye and what differs from kf3vr_settings.ini in a headset's first settings file.
$Profiles = @{
    quest3 = @{ Mpix = '4.57'; Settings = @{ foveation = 'fixed'; frame_generation = 'off' } }
    psvr2  = @{ Mpix = '5.17'; Settings = @{ foveation = 'gaze'; render_scale = '34'; frame_generation = 'off' } }
}

$Sentences = @{
    ok              = 'The headset is connected to the game.'
    no_runtime      = 'The headset software does not answer. Restart Virtual Desktop or SteamVR and try again.'
    no_d3d12        = 'This headset software does not support DirectX 12, which the game needs. Update Virtual Desktop or SteamVR.'
    no_headset      = 'No headset found. Switch it on and connect it to the PC.'
    wrong_gpu       = 'The headset is connected to another graphics card than the one the game runs on.'
    session_refused = 'The headset software refused to start the picture. Close other VR games and try again.'
    no_format       = 'The headset and the game have no picture format in common. Please report this with the log.'
    no_images       = 'The headset software gave no memory for the picture. Close other programs that use the graphics card.'
    draw_setup      = 'The mod could not set up drawing to the headset. Please report this with the log.'
    runtime_error   = 'The headset software reports errors. The mod will try to connect again.'
    session_lost    = 'The connection to the headset was lost. The mod will try to connect again.'
    runtime_lost    = 'The headset software has closed. Start it again, the mod will try to connect.'
    silent          = 'The headset has stopped asking for pictures. If Virtual Desktop has disconnected, connect it again.'
    quit            = 'The game was closed from the menu of the headset.'
    flat            = 'The picture is on the monitor only for now. It returns to the headset when that is ready.'
    stereo          = 'The picture for both eyes is on again.'
    no_scene        = 'The game gave no picture for both eyes, so it is shown on a flat screen in the headset.'
    stalled         = 'The game has shown no new picture for a few seconds. That is normal while a map loads.'
    resumed         = 'The game shows pictures again.'
    restored        = 'The window of the game was minimised and has been restored. Do not minimise it while you play.'
    no_controllers  = 'No controllers found. Switch them on and hold them where the headset can see them.'
    controllers     = 'The controllers work.'
}

function Say([string]$Text) { [Console]::Out.WriteLine(('{0:HH:mm:ss}  {1}' -f (Get-Date), $Text)) }

# A sentence for the player: what is missing and what to do. Nothing has been started then.
function Deny([string]$Text) { throw (New-Object OperationCanceledException $Text) }

# ---- What runs on this PC

function Get-ProcessNames { @([Diagnostics.Process]::GetProcesses() | ForEach-Object { $_.ProcessName; $_.Dispose() }) }

function Test-AntiCheat {
    $names = Get-ProcessNames
    if ($names -match '^(EasyAntiCheat|start_protected_game)') { return $true }
    return @(Get-Service -Name EasyAntiCheat, EasyAntiCheat_EOS -ErrorAction SilentlyContinue | Where-Object { $_.Status -ne 'Stopped' }).Count -gt 0
}

function Assert-Programs {
    if ((New-Object Security.Principal.WindowsPrincipal ([Security.Principal.WindowsIdentity]::GetCurrent())).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
        Deny 'Start this without administrator rights. With them Windows ignores the choice of the headset.' # the OpenXR loader skips XR_RUNTIME_JSON
    }
    $names = Get-ProcessNames
    if ($names -contains $GameName) { Deny 'Killing Floor 3 is already running. Close it first.' }
    if ($names -notcontains 'steam') { Deny 'Steam is not running. Start it, sign in and try again.' }
    # After the normal game its anti-cheat service needs a moment to stop. This only waits, it never touches the service.
    for ($i = 0; Test-AntiCheat; $i++) {
        if ($i -eq 0) { Say 'Easy Anti-Cheat is active, and VR plays only without it. Waiting for up to 40 s for it to stop by itself.' }
        if ($i -ge 20) { Deny 'Easy Anti-Cheat is still active. Close the games that use it and try again.' }
        Start-Sleep -Seconds 2
    }
    $open = @($Browsers | Where-Object { $names -contains $_ })
    if ($open.Count) { Say ("A web browser is open ($($open[0])). Close it before you play: a page in it can make the picture stop or end the game.") }
}

# ---- The installed files

function Get-Sha256([string]$Path) {
    $stream = [IO.File]::OpenRead($Path)
    $sha = [Security.Cryptography.SHA256]::Create()
    try { return [BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-', '') } finally { $sha.Dispose(); $stream.Dispose() }
}

function Assert-Files {
    $exe = Join-Path $Root "$Bin\$GameName.exe"
    if (-not [IO.File]::Exists($exe)) { Deny "Killing Floor 3 was not found in $Root. Install the mod again with Trilex Mod Installer." }
    foreach ($name in @($ModFiles.Keys) + 'kf3vr_headset_probe.exe', 'kf3vr_settings.ini', 'kf3vr_buttons.ini') {
        if (-not [IO.File]::Exists((Join-Path $PSScriptRoot $name))) { Deny "The file $name of the mod is missing. Repair the mod in Trilex Mod Installer." }
    }
    if ((Get-Sha256 $exe) -ne $GameSha256) {
        Deny 'The game has been updated, and this version of the mod does not fit it yet. Look for a new version of the mod in Trilex Mod Installer.'
    }
}

# ---- The headset

function Get-VrPaths {
    $paths = @{ SteamVR = ''; VirtualDesktop = ''; SteamVrSettings = ''; Toolkit = '' }
    $known = @()
    $key = [Microsoft.Win32.RegistryKey]::OpenBaseKey('LocalMachine', 'Registry64').OpenSubKey('SOFTWARE\Khronos\OpenXR\1\AvailableRuntimes')
    if ($key) { $known = @($key.GetValueNames()); $key.Dispose() }
    $registry = Join-Path $env:LOCALAPPDATA 'openvr\openvrpaths.vrpath'
    if ([IO.File]::Exists($registry)) {
        try {
            $vr = [IO.File]::ReadAllText($registry) | ConvertFrom-Json
            $known = @($vr.runtime | ForEach-Object { Join-Path $_ 'steamxr_win64.json' }) + $known
            $paths.SteamVrSettings = Join-Path @($vr.config)[0] 'steamvr.vrsettings'
            $drivers = $vr.PSObject.Properties['external_drivers'] # absent without extra drivers
            if ($drivers) { $paths.Toolkit = @($drivers.Value | ForEach-Object { Join-Path $_ 'bin\win64\psvr2_toolkit_capi.dll' } | Where-Object { [IO.File]::Exists($_) }) | Select-Object -First 1 }
        } catch { Say 'The list of SteamVR''s folders could not be read. Looking in the usual places.' }
    }
    $known += Join-Path $env:ProgramFiles 'Virtual Desktop Streamer\OpenXR\virtualdesktop-openxr.json'
    foreach ($manifest in $known | Where-Object { [IO.File]::Exists($_) }) {
        $name = [IO.Path]::GetFileName($manifest)
        if ($name -eq 'steamxr_win64.json' -and -not $paths.SteamVR) { $paths.SteamVR = $manifest }
        if ($name -eq 'virtualdesktop-openxr.json' -and -not $paths.VirtualDesktop) { $paths.VirtualDesktop = $manifest }
    }
    return $paths
}

# For this process and the ones it starts. What is left of tests or other mods must not reach the game.
function Set-Runtime([string]$Manifest) {
    foreach ($name in @([Environment]::GetEnvironmentVariables().Keys)) {
        if ($name -like 'KF3VR_*' -or $name -in 'XR_ENABLE_API_LAYERS', 'XR_API_LAYER_PATH') { [Environment]::SetEnvironmentVariable($name, $null) }
    }
    $env:XR_RUNTIME_JSON = $Manifest
    # Keep the player's picture settings. Both launch modes use the same CPU path.
    $env:KF3VR_RHI_SPREAD = '1'
    $env:KF3VR_RHI_LEAN = '1'
    # Virtual Desktop's layer for other runtimes has no business in SteamVR.
    $layer = if ([IO.Path]::GetFileName($Manifest) -eq 'virtualdesktop-openxr.json') { $null } else { '1' }
    [Environment]::SetEnvironmentVariable('DISABLE_XR_APILAYER_VIRTUALDESKTOP_OCULUS_COMPATIBILITY', $layer)
}

# One question to the runtime, with the code that the game uses later.
function Invoke-Probe([string]$Manifest) {
    Set-Runtime $Manifest
    $start = New-Object Diagnostics.ProcessStartInfo (Join-Path $PSScriptRoot 'kf3vr_headset_probe.exe')
    $start.UseShellExecute = $false; $start.CreateNoWindow = $true; $start.RedirectStandardOutput = $true
    $start.StandardOutputEncoding = [Text.Encoding]::UTF8
    try {
        $probe = [Diagnostics.Process]::Start($start)
        $answer = $probe.StandardOutput.ReadToEndAsync()
        if (-not $probe.WaitForExit(60000)) { $probe.Kill() }
        return ($answer.Result.Trim() -split "`n")[-1] | ConvertFrom-Json | Where-Object { $_.code }
    } catch { return $null }
}

# SteamVR names the driver, not the headset. Its settings hold the model it saw last, and it has just seen one.
function Get-SteamVrModel([string]$Settings) {
    if (-not [IO.File]::Exists($Settings)) { return '' }
    $found = [regex]::Match([IO.File]::ReadAllText($Settings), '"HMDModel"\s*:\s*"([^"]+)"')
    return $found.Groups[1].Value
}

function Get-HeadsetKind([string]$Name) {
    if ($Name -match 'playstation|ps\s?vr2') { return 'psvr2' }
    if ($Name -match 'quest') { return 'quest3' }
    return ''
}

function New-Found($Info, [string]$Via, [string]$Manifest, [string]$Settings) {
    $name = [string]$Info.system
    if ($Via -eq 'SteamVR' -and -not (Get-HeadsetKind $name)) {
        $model = Get-SteamVrModel $Settings
        if ($model) { $name = $model }
    }
    return @{ Name = $name; Kind = (Get-HeadsetKind $name); Via = $Via; Manifest = $Manifest; Info = $Info }
}

<# SteamVR runs: it has the headset, so it is asked first. The Streamer also runs without a headset. Confirm with a probe.
Both at once with a Quest: Virtual Desktop's own runtime is the shorter way to the headset, but SteamVR has to leave first. #>
function Find-Headset([hashtable]$Paths, [int]$Seconds) {
    $end = (Get-Date).AddSeconds($Seconds); $leave = $null; $told = $false
    while ($true) {
        $names = Get-ProcessNames
        $steam = $Paths.SteamVR -and $names -contains 'vrserver'
        $desktop = $Paths.VirtualDesktop -and $names -contains 'VirtualDesktop.Streamer'
        $last = $null
        if ($steam) {
            $last = Invoke-Probe $Paths.SteamVR
            if ($last -and $last.code -eq 'ok') {
                $found = New-Found $last 'SteamVR' $Paths.SteamVR $Paths.SteamVrSettings
                if (-not $desktop -or $found.Kind -eq 'psvr2') { return $found }
                if (-not $leave) {
                    $direct = Invoke-Probe $Paths.VirtualDesktop
                    if (-not $direct -or $direct.code -ne 'ok') { return $found }
                    $leave = (Get-Date).AddSeconds(20)
                    Say 'Your headset is connected through Virtual Desktop, and SteamVR is open too. Close SteamVR within 20 s to play directly through Virtual Desktop, which is faster. Otherwise the game uses SteamVR.'
                }
                if ((Get-Date) -ge $leave) { return $found }
                Start-Sleep -Seconds 1
                continue
            }
        }
        if ($desktop) {
            $answer = Invoke-Probe $Paths.VirtualDesktop
            if ($answer -and $answer.code -eq 'ok') { return New-Found $answer 'Virtual Desktop' $Paths.VirtualDesktop '' }
            if ($answer) { $last = $answer }
        }
        # Software that is still starting answers with errors, so those get time as well. Other answers do not change by waiting.
        $code = if ($last) { [string]$last.code } else { 'no_headset' }
        if ($code -notin 'no_headset', 'no_runtime', 'runtime_error' -or (Get-Date) -ge $end) {
            $text = if ($Sentences.ContainsKey($code)) { $Sentences[$code] } else { "The headset software does not work properly ($code)." }
            Deny $text
        }
        if (-not $told) {
            $told = $true
            Say "No headset yet. Quest 3: connect to this PC in Virtual Desktop. PS VR2: switch it on and start SteamVR. Waiting for up to $([math]::Ceiling($Seconds / 60)) min."
        }
        Start-Sleep -Seconds 3
    }
}

# Each headset has a settings file of its own, which the panel in the game changes. The first start writes it, no update replaces it.
function Get-SettingsFile([string]$Kind, [bool]$UseClarity = $false) {
    $base = Join-Path $PlayerFolder "kf3vr_$Kind.ini"
    $path = if ($UseClarity) { Join-Path $PlayerFolder "kf3vr_${Kind}_clarity.ini" } else { $base }
    if ([IO.File]::Exists($path)) { return $path }
    $source = if ($UseClarity -and [IO.File]::Exists($base)) { $base } else { Join-Path $PSScriptRoot 'kf3vr_settings.ini' }
    $text = [IO.File]::ReadAllText($source)
    $values = $Profiles[$Kind].Settings.Clone()
    if ($UseClarity) {
        $values.resolution = '100'
        $values.foveation_strength = if ($Kind -eq 'psvr2') { 'weak' } else { 'medium' }
        $values.anti_aliasing = 'dlaa'
        $values.dlss_model = 'good'
        $values.shadows = 'reduced'
        $values.render_scale = if ($Kind -eq 'psvr2') { '34' } else { '54' }
        $values.sharpness = '15'
    }
    foreach ($entry in $values.GetEnumerator()) {
        $line = [regex]"(?m)^($($entry.Key)\s*=\s*)\S+"
        if ($line.Matches($text).Count -ne 1) { throw "kf3vr_settings.ini has no single line for $($entry.Key)" }
        $text = $line.Replace($text, "`${1}$($entry.Value)")
    }
    $null = [IO.Directory]::CreateDirectory($PlayerFolder)
    [IO.File]::WriteAllText($path, $text)
    return $path
}

# A player's own button layout goes first and survives updates. A copy of an earlier version's layout that nobody changed
# does not count as one: with it the buttons would not match the guide any more. It stays where it is.
function Get-ButtonsFile {
    $own = Join-Path $PlayerFolder 'kf3vr_buttons.ini'
    $shipped = Join-Path $PSScriptRoot 'kf3vr_buttons.ini'
    if (-not [IO.File]::Exists($own)) { return $shipped }
    $hash = [Security.Cryptography.SHA256]::Create()
    try { $sum = [BitConverter]::ToString($hash.ComputeHash([Text.Encoding]::UTF8.GetBytes([IO.File]::ReadAllText($own).Replace("`r", '')))).Replace('-', '') }
    finally { $hash.Dispose() }
    if ($FormerButtons -notcontains $sum) { Say "Your own buttons are in use: $own"; return $own }
    Say "The buttons of this version are in use. $own is an unchanged copy of an older layout."
    return $shipped
}

# ---- The folder the game runs from

# Links go first and one by one, so that nothing behind them is ever deleted.
function Remove-Session([string]$Path) {
    if (-not [IO.Directory]::Exists($Path)) { return }
    if ([IO.File]::GetAttributes($Path) -band [IO.FileAttributes]::ReparsePoint) { throw "$Path is a link. It was not deleted." }
    foreach ($folder in [IO.Directory]::GetDirectories($Path)) {
        if ([IO.File]::GetAttributes($folder) -band [IO.FileAttributes]::ReparsePoint) { [IO.Directory]::Delete($folder, $false) }
        else { Remove-Session $folder }
    }
    foreach ($file in [IO.Directory]::GetFiles($Path)) { [IO.File]::Delete($file) } # one of two names of a file: the game keeps the other
    [IO.Directory]::Delete($Path, $false)
}

# A program that has just ended can hold a file for a moment, and for longer while Windows writes a crash report.
function Clear-Session {
    for ($i = 0; ; $i++) {
        try { Remove-Session $Session; return $true } catch {
            if ($i -ge 40) { Say "The folder $Session could not be tidied up: $($_.Exception.Message) The next start does it."; return $false }
            Start-Sleep -Milliseconds 500
        }
    }
}

function New-Link([string]$Option, [string]$Link, [string]$Target) {
    # Through variables: a folder name can hold characters that cmd or PowerShell would read as their own.
    $env:TRILEX_LINK = $Link; $env:TRILEX_TARGET = $Target
    $answer = & $env:ComSpec /d /v:on /c "mklink $Option `"!TRILEX_LINK!`" `"!TRILEX_TARGET!`" 2>&1"
    if ($LASTEXITCODE -ne 0) { Deny "Windows could not link $Target ($answer). The game has to be on a drive with the NTFS file system." }
}

function New-Session {
    $game = Join-Path $Session 'Nightfall'
    $programs = Join-Path $Session $Bin
    $null = [IO.Directory]::CreateDirectory($programs)
    New-Link '/J' (Join-Path $Session 'Engine') (Join-Path $Root 'Engine')
    foreach ($name in 'Content', 'Plugins') {
        $folder = Join-Path $Root "Nightfall\$name"
        if ([IO.Directory]::Exists($folder)) { New-Link '/J' (Join-Path $game $name) $folder }
    }
    foreach ($folder in [IO.Directory]::GetDirectories((Join-Path $Root $Bin))) { New-Link '/J' (Join-Path $programs ([IO.Path]::GetFileName($folder))) $folder }
    foreach ($pair in @((Join-Path $Root 'Nightfall'), $game), @((Join-Path $Root $Bin), $programs)) {
        foreach ($file in [IO.Directory]::GetFiles($pair[0])) {
            $name = [IO.Path]::GetFileName($file)
            if ($ModFiles.Values -contains $name) { continue } # never write through a link into the game
            New-Link '/H' (Join-Path $pair[1] $name) $file
        }
    }
    foreach ($entry in $ModFiles.GetEnumerator()) { [IO.File]::Copy((Join-Path $PSScriptRoot $entry.Key), (Join-Path $programs $entry.Value), $false) }
    return Join-Path $programs "$GameName.exe"
}

# ---- The running game

function New-Reader([string]$Path) {
    return @{ Path = $Path; At = 0L; Rest = ''; Decoder = [Text.Encoding]::UTF8.GetDecoder(); Codes = (New-Object Collections.Generic.List[string])
        Seen = $false; Blocked = $false; Page = ''; Asks = $false; Answered = $null; Closing = $false; Pressed = $null; Lost = $false }
}

# Turns one line of the mod's log into a sentence, or into nothing.
function Read-Line([hashtable]$Reader, [string]$Line) {
    if ($Line -match 'Armory views: (.*), dialogs (\d+)') {
        $page = $Matches[1]; $asks = $Matches[2] -ne '0'
        $Reader.Answered = if ($Reader.Asks -and -not $asks -and $page -eq $Reader.Page) { [Diagnostics.Stopwatch]::StartNew() } else { $null }
        $Reader.Page = $page; $Reader.Asks = $asks; $Reader.Pressed = $null; return
    }
    # The mod says that the game closes, and the game lets go of DLSS then. New pictures after that mean a change of the image settings.
    if ($Line.Contains('Headset: the game is leaving') -or $Line.Contains('NGX release feature')) { $Reader.Closing = $true; return }
    if ($Line.Contains('FrameTimes ') -or $Line.Contains('RenderPose ')) { $Reader.Closing = $false; return }
    if ($Line -match 'Pad buttons=0x(?!0000)') {
        if ($Reader.Page -eq 'NF_TitleSplashView_WDGT_C' -and -not $Reader.Asks -and $null -eq $Reader.Pressed) { $Reader.Pressed = [Diagnostics.Stopwatch]::StartNew() }
        return
    }
    if ($Line.Contains('GpuCrash: DEVICE LOST')) { $Reader.Lost = $true; return }
    if ($Line -match 'Offline guard: BLOCKED,\s*(.*)') {
        $Reader.Blocked = $true
        return "The mod switched itself off, because this is not a clean offline solo game: $($Matches[1]) To play online, start the game from Steam as usual."
    }
    if ($Line.Contains('did not match pinned')) { $Reader.Blocked = $true; return 'This is another version of the game than the one the mod was made for.' }
    if ($Line -match 'Headset: code=(\w+)(.*)') {
        $code = $Matches[1]; $rest = $Matches[2].Trim()
        $Reader.Codes.Add($code)
        $text = if ($Sentences.ContainsKey($code)) { $Sentences[$code] } else { "The mod reports: $code $rest" }
        if ($code -ne 'quit' -and $rest.Contains('no more tries')) { $text += ' The mod will not try again, the game goes on on the monitor.' }
        return $text
    }
}

function Read-Log([hashtable]$Reader) {
    if (-not [IO.File]::Exists($Reader.Path)) { return }
    $Reader.Seen = $true
    try {
        $stream = New-Object IO.FileStream $Reader.Path, 'Open', 'Read', 'ReadWrite, Delete'
        try {
            $null = $stream.Seek($Reader.At, 'Begin')
            $bytes = New-Object byte[] ([int]($stream.Length - $Reader.At))
            $count = $stream.Read($bytes, 0, $bytes.Length)
        } finally { $stream.Dispose() }
    } catch [IO.IOException] { return }
    $Reader.At += $count
    $chars = New-Object char[] ($count + 4)
    $length = $Reader.Decoder.GetChars($bytes, 0, $count, $chars, 0)
    $lines = ($Reader.Rest + (New-Object string $chars, 0, $length)) -split "`r?`n"
    $Reader.Rest = $lines[-1]
    for ($i = 0; $i -lt $lines.Length - 1; $i++) {
        $text = Read-Line $Reader $lines[$i]
        if ($text) { Say $text }
    }
}

# Some starts stay on "loading profile data" for ever, and only a new start helps.
function Test-Hang([hashtable]$Reader) { return $null -ne $Reader.Pressed -and $Reader.Pressed.Elapsed.TotalSeconds -gt $HangSeconds }

# A question on the page, or one just answered: most likely the player was leaving the game.
function Test-Leaving([hashtable]$Reader) { return $Reader.Asks -or ($null -ne $Reader.Answered -and $Reader.Answered.Elapsed.TotalSeconds -lt $LeavingSeconds) }

function Stop-Game($Game) {
    if ($Game.HasExited) { return }
    $Game.Refresh()
    $null = $Game.CloseMainWindow() # as the X of the window, so that the game saves as it always does
    if ($Game.WaitForExit(20000)) { return }
    $Game.Kill()
    if (-not $Game.WaitForExit(10000)) { Say 'The game does not close. Restart the PC before you play again.' }
}

# A crash leaves the game's report window open, and that program runs from the session folder.
function Close-CrashReport {
    foreach ($report in [Diagnostics.Process]::GetProcessesByName('CrashReportClient')) {
        try { if ($report.MainModule.FileName.StartsWith($Session + '\', 'OrdinalIgnoreCase')) { $report.Kill(); $null = $report.WaitForExit(5000) } } catch { } finally { $report.Dispose() }
    }
}

function New-LogFolder {
    $logs = Join-Path $PlayerFolder 'Logs'
    $folder = Join-Path $logs (Get-Date -Format 'yyyyMMdd-HHmmss')
    $null = [IO.Directory]::CreateDirectory($folder)
    # Only folders with a name that this function gives.
    foreach ($old in @([IO.Directory]::GetDirectories($logs) | Where-Object { [IO.Path]::GetFileName($_) -match '^\d{8}-\d{6}$' } | Sort-Object -Descending | Select-Object -Skip $KeptLogs)) {
        try { [IO.Directory]::Delete($old, $true) } catch { }
    }
    return $folder
}

function Start-Vr([hashtable]$Found, [string]$Kind, [string]$Toolkit) {
    $folder = New-LogFolder
    Set-Runtime $Found.Manifest
    $env:SteamAppId = '1430190'; $env:SteamGameId = '1430190'
    $env:KF3VR_NATIVE_ENABLE = '1'; $env:KF3VR_HEADSET = '1'; $env:KF3VR_LOG_DIR = $folder
    $env:KF3VR_SETTINGS = Get-SettingsFile $Kind $Clarity.IsPresent
    $env:KF3VR_BUTTONS = Get-ButtonsFile
    $env:KF3VR_EYE_MPIX = $Profiles[$Kind].Mpix
    if ($Toolkit) { $env:KF3VR_TOOLKIT = $Toolkit }
    [ordered]@{ headset = $Found.Name; via = $Found.Via; settings = $Kind; probe = $Found.Info; mod = (Get-Sha256 (Join-Path $PSScriptRoot 'kf3vr.dll')) } |
        ConvertTo-Json | Set-Content -LiteralPath (Join-Path $folder 'start.json') -Encoding UTF8

    $game = $null; $failures = 0
    try {
        while ($true) {
            $exe = New-Session
            $start = New-Object Diagnostics.ProcessStartInfo $exe, '-game -windowed -ResX=1920 -ResY=1080 -ForceRes'
            $start.UseShellExecute = $false; $start.WorkingDirectory = $Session
            $game = [Diagnostics.Process]::Start($start)
            $clock = [Diagnostics.Stopwatch]::StartNew()
            Say 'The game is starting. Put the headset on. To stop, leave the game through its menu or press Ctrl+C in this window.'
            $reader = New-Reader (Join-Path $folder "kf3-native-$($game.Id).log")
            while (-not $game.HasExited) {
                Read-Log $reader
                if ($reader.Blocked -or $reader.Lost -or (Test-Hang $reader) -or ($reader.Codes.Count -and $reader.Codes[-1] -eq 'quit')) { break }
                if (-not $reader.Seen -and $clock.Elapsed.TotalSeconds -gt 45) { break } # without the mod there is no guard either
                Start-Sleep -Milliseconds 500
            }
            Read-Log $reader
            $code = if ($game.HasExited) { $game.ExitCode } else { 0 }
            $hangs = Test-Hang $reader
            $crashed = $reader.Lost -or ($code -ne 0 -and -not $reader.Closing) # a game that fails while it closes was left all the same
            $leaving = Test-Leaving $reader
            $connected = $reader.Codes -contains 'ok'
            $quit = $reader.Codes.Count -and $reader.Codes[-1] -eq 'quit'
            if ($crashed -and $code -ne 0) { Say ('The game ended with an error (0x{0:X8}).' -f $code) }
            if (-not $reader.Seen) { Say 'The mod did not load, so the game was closed. Repair the mod in Trilex Mod Installer.' }
            elseif (-not $connected -and -not $reader.Blocked) { Say 'The game closed before it reached the headset. Check that Steam is signed in and try again.' }
            if ($clock.Elapsed.TotalSeconds -gt 600) { $failures = 0 }
            $again = $connected -and -not $reader.Blocked -and -not $quit -and ($hangs -or ($crashed -and -not $leaving)) -and $failures -lt $Restarts
            if ($connected -and $crashed -and $leaving) { Say 'If you did not leave the game yourself, start it again.' }
            if (-not $again) { if ($connected -and -not $crashed -and -not $hangs -and -not $reader.Blocked) { return 0 } else { return 1 } }
            $failures++
            $why = if ($hangs) { 'The game hangs while it loads the profile.' } else { 'The game has crashed.' }
            Say "$why It starts again by itself, you can keep the headset on. To stop, press Ctrl+C in this window."
            Stop-Game $game
            Close-CrashReport
            if (-not (Clear-Session)) { return 1 }
            Assert-Programs
        }
    } finally {
        if ($game) { Stop-Game $game; Close-CrashReport }
        $null = Clear-Session
        Say "The log of this session: $folder"
    }
}

function Invoke-Main {
    $one = New-Object Threading.Mutex $false, 'Local\KF3VR-session'
    $mine = $false
    try {
        try { $mine = $one.WaitOne(0) } catch [Threading.AbandonedMutexException] { $mine = $true }
        if (-not $mine) { Deny 'Killing Floor 3 VR is already running in another window.' }
        Assert-Files
        if ($CheckOnly) {
            if ((Get-ProcessNames) -contains $GameName) { Deny 'Killing Floor 3 is running. Close it first.' }
            if (-not (Clear-Session)) { return 1 }
            try { $null = New-Session } finally { $clean = Clear-Session }
            if (-not $clean) { return 1 }
            Say 'KF3VR_FILES_OK. The game was not started.'
        } else {
            Assert-Programs
            if (-not (Clear-Session)) { return 1 }
        }
        $paths = Get-VrPaths
        if ($RuntimeManifest) {
            $info = Invoke-Probe ([IO.Path]::GetFullPath($RuntimeManifest))
            if (-not $info -or $info.code -ne 'ok') { Deny "The runtime $RuntimeManifest has no headset." }
            $found = New-Found $info 'the chosen runtime' ([IO.Path]::GetFullPath($RuntimeManifest)) ''
        } else {
            $seconds = if ($CheckOnly) { 0 } else { 180 }
            $found = Find-Headset $paths $seconds
        }
        $kind = if ($Headset -ne 'auto') { $Headset } elseif ($found.Kind) { $found.Kind } else { 'quest3' }
        Say "Headset: $($found.Name), through $($found.Via)."
        if (-not $found.Kind -and $Headset -eq 'auto') { Say 'The mod was made for Quest 3 and PS VR2. This headset starts with the settings for Quest 3.' }
        if ($CheckOnly) { return 0 }
        Say 'Killing Floor 3 VR plays offline solo only. For online games start the game from Steam as usual.'
        $toolkit = if ($kind -eq 'psvr2') { [string]$paths.Toolkit } else { '' }
        return Start-Vr $found $kind $toolkit
    } catch [OperationCanceledException] {
        Say $_.Exception.Message
        return 2
    } finally {
        if ($mine) { $one.ReleaseMutex() }
        $one.Dispose()
    }
}

if ($MyInvocation.InvocationName -eq '.') { return } # tests load the functions this way
try { $Host.UI.RawUI.WindowTitle = 'Killing Floor 3 VR' } catch { }
try { $result = @(Invoke-Main)[-1] } catch { Say "Something went wrong: $($_.Exception.Message)"; $result = 1 }
if ($result -ne 0 -and -not $NoPause) { $null = Read-Host 'Press Enter to close this window' }
exit $result
