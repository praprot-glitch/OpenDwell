[CmdletBinding()]
param([string] $BuildDirectory = 'dist', [switch] $ExpectUnelevatedUiAccess)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT' -or [IntPtr]::Size -ne 8) { throw 'Tests require 64-bit Windows PowerShell or PowerShell 7.' }
$assembly = [Reflection.Assembly]::LoadFile((Resolve-Path -LiteralPath (Join-Path $BuildDirectory 'OpenDwell.exe')).Path)
$launcher = [Reflection.Assembly]::LoadFile((Resolve-Path -LiteralPath (Join-Path $BuildDirectory 'OpenDwell-Startup.exe')).Path)
$launchFactory = $launcher.GetType('StartupLauncher', $true).GetMethod('CreateStartInfo')
$launchInfo = $launchFactory.Invoke($null, @('C:\Program Files\Open Dwell\OpenDwell.exe','C:\Program Files\Open Dwell'))
if ($ExpectUnelevatedUiAccess) {
    if (!$launchInfo.UseShellExecute -or $launchInfo.Verb -ne 'open') { throw 'The standard-user UIAccess launcher must use shell activation without runas.' }
} else {
    $runtimeCheck = $assembly.GetType('OpenDwellRuntime', $true)
    $isStoreVariant = $runtimeCheck.GetProperty('IsStoreBuild').GetValue($null, $null)
    if ($isStoreVariant) {
        if ($launchInfo.UseShellExecute -or $launchInfo.Verb -ne '') { throw 'Store launch must remain unelevated without shell activation.' }
    } elseif (!$launchInfo.UseShellExecute -or $launchInfo.Verb -ne 'runas') { throw 'Default administrator launch policy changed.' }
}
Write-Output 'PASS startup launch policy: the compiled launcher uses the intended activation and elevation mode'
$watchdogFactory=$assembly.GetType('SystemCursorRing',$true).GetMethod('WatchdogStartInfo',[Reflection.BindingFlags]'Static,NonPublic')
$watchdogInfo=$watchdogFactory.Invoke($null,@('C:\Program Files\Open Dwell\OpenDwell.exe',[int]123,[long]987654321,'00112233445566778899aabbccddeeff'))
if(!$watchdogInfo.UseShellExecute -or $watchdogInfo.Verb -ne 'open' -or $watchdogInfo.WindowStyle -ne [Diagnostics.ProcessWindowStyle]::Hidden -or $watchdogInfo.WorkingDirectory -ne 'C:\Program Files\Open Dwell' -or $watchdogInfo.Arguments -ne '--cursor-watchdog 123 987654321 00112233445566778899aabbccddeeff'){throw 'Cursor recovery must activate the same signed UIAccess executable without runas, preserving parent identity and hidden launch.'}
Write-Output 'PASS cursor recovery launch: shell UIAccess activation without runas; exact parent identity and hidden window'
$commandLine = $assembly.GetType('OpenDwellCommandLine', $true).GetMethod('IsUtility')
$commandCases = @(
    @{Arguments=@('--self-test');Valid=$true},
    @{Arguments=@('--preview','preview.png');Valid=$true},
    @{Arguments=@('--preview-circle','preview.png','--game-pointer');Valid=$true},
    @{Arguments=@('unknown');Valid=$false},
    @{Arguments=@('--preview');Valid=$false},
    @{Arguments=@('--preview',' ');Valid=$false},
    @{Arguments=@('--self-test','extra');Valid=$false},
    @{Arguments=@('--preview','preview.png','extra');Valid=$false},
    @{Arguments=@('--preview-circle','preview.png','--game-pointer','extra');Valid=$false}
)
foreach($case in $commandCases){
    $arguments=[object[]]::new(1);$arguments[0]=[string[]]$case.Arguments
    if([bool]$commandLine.Invoke($null,$arguments) -ne $case.Valid){throw 'Invalid/incomplete arguments must not bypass single-instance protection.'}
}
Write-Output 'PASS command-line validation: utility modes only; malformed arguments cannot start a second clicker'
$runtime = $assembly.GetType('OpenDwellRuntime', $false)
if ($null -ne $runtime) {
    try { [void]$runtime.GetMethod('SelfTest').Invoke($null, $null) }
    catch { if ($_.Exception.InnerException) { throw $_.Exception.InnerException }; throw }
    Write-Output 'PASS OpenDwellRuntime: writable paths, variant isolation and cursor-recovery gate'
}
foreach ($name in @('ClickSound','GamePointerSynchronizer','RelativeGameMotion','SystemCursorRing')) {
    $type = $assembly.GetType($name, $true)
    try { [void]$type.GetMethod('SelfTest').Invoke($null, $null) }
    catch { if ($_.Exception.InnerException) { throw $_.Exception.InnerException }; throw }
    Write-Output "PASS $name"
}
# Only private bitmap/cursor resources and fake input delegates are used here.
# No application Main, visible windows, live mouse events, settings or registry writes.
$pulseType = $assembly.GetType('MousePulse', $true)
$begin = $pulseType.GetMethod('Begin')
$tick = $pulseType.GetMethod('Tick')
$cancel = $pulseType.GetMethod('Cancel')
$drag = $pulseType.GetMethod('BeginDrag', [type[]]@([Func[uint32,bool]]))
function Assert([bool] $Condition, [string] $Message) { if (!$Condition) { throw $Message } }
function New-Pulse { [Activator]::CreateInstance($pulseType, $true) }
function Begin-Pulse($Pulse, [bool] $Right, [bool] $Twice, $Sender) {
    [void]$begin.Invoke($Pulse, @($Right, $Twice, [int]120, [int]100, [long]1000, $Sender))
}
function Tick-Pulse($Pulse, [long] $At) { [bool]$tick.Invoke($Pulse, @($At)) }
foreach ($right in @($false, $true)) {
    $events = [Collections.Generic.List[uint32]]::new()
    $sender = [Func[uint32,bool]]{ param($flag) $events.Add($flag); return $true }.GetNewClosure()
    $pulse = New-Pulse
    Begin-Pulse $pulse $right $false $sender
    Assert ($events.Count -eq 1) 'A single click must start with one down.'
    Assert (!(Tick-Pulse $pulse 1119)) 'A click must not release before its press time.'
    Assert (Tick-Pulse $pulse 1120) 'A click must finish when its press time expires.'
    $down = if ($right) { 8 } else { 2 }; $up = if ($right) { 16 } else { 4 }
    Assert ($events.Count -eq 2 -and $events[0] -eq $down -and $events[1] -eq $up) 'Incorrect mouse down/up sequence.'
    [void]$cancel.Invoke($pulse, $null)
    Assert ($events.Count -eq 2) 'Cancelling an idle click must not send another event.'
}
$events = [Collections.Generic.List[uint32]]::new()
$sender = [Func[uint32,bool]]{ param($flag) $events.Add($flag); return $true }.GetNewClosure()
$pulse = New-Pulse
Begin-Pulse $pulse $false $true $sender
Assert (!(Tick-Pulse $pulse 1120)) 'Double click must wait after its first up.'
Assert (!(Tick-Pulse $pulse 1219)) 'Double click must respect the configured gap.'
Assert (!(Tick-Pulse $pulse 1220)) 'The second down must not complete a double click.'
Assert (Tick-Pulse $pulse 1340) 'The second up must complete a double click.'
Assert (($events -join ',') -eq '2,4,2,4') 'Double click must have exactly two down/up pairs.'
$events = [Collections.Generic.List[uint32]]::new()
$sender = [Func[uint32,bool]]{ param($flag) $events.Add($flag); return $true }.GetNewClosure()
$pulse = New-Pulse
[void]$drag.Invoke($pulse, @($sender))
Assert (!(Tick-Pulse $pulse 100000)) 'Drag must stay held until explicitly released.'
[void]$cancel.Invoke($pulse, $null)
Assert (($events -join ',') -eq '2,4') 'Drag cancellation must release exactly once.'
$events = [Collections.Generic.List[uint32]]::new()
$retryState = @{FailedUp=$false}
$sender = [Func[uint32,bool]]{ param($flag)
    $events.Add($flag)
    if ($flag -eq 4 -and !$retryState.FailedUp) { $retryState.FailedUp=$true; return $false }
    return $true
}.GetNewClosure()
$pulse = New-Pulse
Begin-Pulse $pulse $false $false $sender
Assert (!(Tick-Pulse $pulse 1120)) 'A failed up must remain pending.'
Assert (Tick-Pulse $pulse 1140) 'A pending up must retry and finish.'
Assert (($events -join ',') -eq '2,4,4') 'Release retry must never send another down.'
Write-Output 'PASS MousePulse: left/right, double timing, drag release and failed-up retry'
$compatibility = $assembly.GetType('DesktopClickCompatibility', $true).GetMethod('ShouldBatch')
foreach($name in @('Anno1404','Anno1404Addon','eurotrucks2','SyberiaHD','osk','OSK')) {
    foreach($mode in @('Left','Right','Double','Drag')) {
        foreach($fullscreen in @($false,$true)) {
            Assert (!$compatibility.Invoke($null,@($name,$mode,$fullscreen))) 'Known games and OSK must keep their tested timed/held delivery.'
        }
    }
}
foreach($process in @('explorer','EXPLORER','NortonUI','nortonui')) {
    foreach($mode in @('Left','Right','Double')) {
        foreach($fullscreen in @($false,$true)) {
            Assert ($compatibility.Invoke($null,@($process,$mode,$fullscreen))) 'Existing shell/Norton paired delivery must be retained, including full-monitor shell windows.'
        }
    }
}
foreach($process in @('brave','notepad','unknown','OtherApp',$null)) {
    foreach($mode in @('Left','Right','Double')) {
        Assert ($compatibility.Invoke($null,@($process,$mode,$false))) 'Ordinary desktop apps must queue the complete click sequence.'
        Assert (!$compatibility.Invoke($null,@($process,$mode,$true))) 'Unrecognized fullscreen games must retain timed delivery.'
    }
}
foreach($process in @('explorer','NortonUI','notepad','unknown')) {
    foreach($mode in @('Drag','Start','invalid')) {
        Assert (!$compatibility.Invoke($null,@($process,$mode,$false))) 'Held drags and toolbar actions must never become ordinary click batches.'
    }
}
$coversMonitor=$assembly.GetType('DesktopClickCompatibility',$true).GetMethod('CoversMonitor')
foreach($monitor in @([Drawing.Rectangle]::new(0,0,3840,2160),[Drawing.Rectangle]::new(-3840,-2160,3840,2160))) {
    Assert ($coversMonitor.Invoke($null,@($monitor,$monitor))) 'Fullscreen 4K must retain timed clicks.'
    $borderless=[Drawing.Rectangle]::new($monitor.Left-1,$monitor.Top-1,$monitor.Width+2,$monitor.Height+2)
    Assert ($coversMonitor.Invoke($null,@($borderless,$monitor))) 'Borderless fullscreen must retain timed clicks.'
    $windowed=[Drawing.Rectangle]::new($monitor.Left+40,$monitor.Top+60,1000,700)
    Assert (!$coversMonitor.Invoke($null,@($windowed,$monitor))) 'A normal window must permit desktop click batches.'
}
Assert ($coversMonitor.Invoke($null,@([Drawing.Rectangle]::Empty,[Drawing.Rectangle]::Empty))) 'Unavailable bounds must conservatively retain timed delivery.'
$pair=$pulseType.GetMethod('BeginPair')
foreach($right in @($false,$true)) {
    $batchState=@{Calls=0;Flags=''}
    $batch=[Func[uint32[],uint32]]{param($flags) $batchState.Calls++;$batchState.Flags=$flags -join ',';return [uint32]2}.GetNewClosure()
    $events=[Collections.Generic.List[uint32]]::new()
    $release=[Func[uint32,bool]]{param($flag) $events.Add($flag);return $true}.GetNewClosure()
    $pulse=New-Pulse
    Assert ($pair.Invoke($pulse,@($right,$false,[long]1000,$batch,$release))) 'A fully queued pair must complete synchronously.'
    $expected=if($right){'8,16'}else{'2,4'}
    Assert ($batchState.Calls -eq 1 -and $batchState.Flags -eq $expected) 'Down and up must be submitted together, in order.'
    Assert (!$pulse.Busy -and !(Tick-Pulse $pulse 100000)) 'A completed pair must not leave a timed click behind.'
    [void]$cancel.Invoke($pulse,$null)
    Assert ($events.Count -eq 0) 'A completed pair must never send a duplicate release.'
}
foreach($accepted in @(0,1)) {
    $inserted=$accepted
    $batch=[Func[uint32[],uint32]]{param($flags) return [uint32]$inserted}.GetNewClosure()
    $events=[Collections.Generic.List[uint32]]::new()
    $retryState=@{FailedUp=$false}
    $release=[Func[uint32,bool]]{param($flag) $events.Add($flag);if(!$retryState.FailedUp){$retryState.FailedUp=$true;return $false};return $true}.GetNewClosure()
    $pulse=New-Pulse
    Assert (!$pair.Invoke($pulse,@($false,$false,[long]1000,$batch,$release))) 'A partial or blocked batch must report failure.'
    if($accepted -eq 0){Assert (!$pulse.Busy -and !(Tick-Pulse $pulse 100000) -and $events.Count -eq 0) 'A rejected pair must not invent a press or retry it.'}
    else {
        Assert ($pulse.Busy -and !(Tick-Pulse $pulse 1000)) 'A partial pair must retain and retry its pending release.'
        Assert (Tick-Pulse $pulse 1020) 'The pending release must complete when accepted.'
        Assert (($events -join ',') -eq '4,4') 'Partial-pair recovery must only retry up, never down.'
    }
}
$batchState=@{Calls=0;Flags=''}
$batch=[Func[uint32[],uint32]]{param($flags) $batchState.Calls++;$batchState.Flags=$flags -join ',';return [uint32]4}.GetNewClosure()
$sender=[Func[uint32,bool]]{param($flag) throw 'A completed double batch must not need another event.'}
$pulse=New-Pulse
Assert ($pair.Invoke($pulse,@($false,$true,[long]1000,$batch,$sender))) 'A double click must complete as one ordered four-event batch.'
Assert ($batchState.Calls -eq 1 -and $batchState.Flags -eq '2,4,2,4' -and !$pulse.Busy) 'Double must contain exactly two left press/release pairs.'
Assert (!(Tick-Pulse $pulse 100000)) 'A completed double batch must not schedule another click.'
foreach($inserted in @(0,1,2,3)) {
    $count=$inserted
    $batch=[Func[uint32[],uint32]]{param($flags) return [uint32]$count}.GetNewClosure()
    $events=[Collections.Generic.List[uint32]]::new()
    $sender=[Func[uint32,bool]]{param($flag) $events.Add($flag);return $true}.GetNewClosure()
    $pulse=New-Pulse
    Assert (!$pair.Invoke($pulse,@($false,$true,[long]1000,$batch,$sender))) 'A partial double batch must report failure without replaying it.'
    if(($inserted % 2) -eq 1){Assert ($pulse.Busy -and (Tick-Pulse $pulse 1000) -and ($events -join ',') -eq '4') 'An odd partial batch must release the remaining down exactly once.'}
    else {Assert (!$pulse.Busy -and !(Tick-Pulse $pulse 1000) -and $events.Count -eq 0) 'An even partial batch has no held button and must not invent another press.'}
}
$batchState=@{Calls=0}
$batch=[Func[uint32[],uint32]]{param($flags) $batchState.Calls++;return [uint32]2}.GetNewClosure()
$sender=[Func[uint32,bool]]{param($flag) return $true}
$pulse=New-Pulse
[void]$drag.Invoke($pulse,@($sender))
Assert (!$pair.Invoke($pulse,@($false,$false,[long]1000,$batch,$sender)) -and $batchState.Calls -eq 0) 'A batch must not interrupt an active drag.'
[void]$cancel.Invoke($pulse,$null)
Write-Output 'PASS desktop click pairs: profile isolation, single-call delivery, no duplicate clicks, blocked/partial recovery'
$rightDrag=$pulseType.GetMethod('BeginDrag',[type[]]@([bool],[Func[uint32,bool]]))
foreach($right in @($false,$true)) {
    $events=[Collections.Generic.List[uint32]]::new()
    $sender=[Func[uint32,bool]]{param($flag) $events.Add($flag);return $true}.GetNewClosure()
    $pulse=New-Pulse
    [void]$rightDrag.Invoke($pulse,@($right,$sender))
    [void]$rightDrag.Invoke($pulse,@($right,$sender))
    Assert ($pulse.Dragging -and !(Tick-Pulse $pulse 100000) -and $events.Count -eq 1) 'Held buttons must send down only once and stay held during movement/waiting.'
    Assert ($pulse.HoldingRight -eq $right -and $pulse.HoldingLeft -ne $right) 'A hold must track the correct mouse button.'
    [void]$cancel.Invoke($pulse,$null)
    [void]$cancel.Invoke($pulse,$null)
    $expected=if($right){'8,16'}else{'2,4'}
    Assert (!$pulse.Busy -and ($events -join ',') -eq $expected) 'Ending a left/right hold must release exactly once.'
}
Write-Output 'PASS held buttons: left drag and right hold stay down without repeats and release once'
$placementType = $assembly.GetType('DwellClicker', $true)
$privateStatic = [Reflection.BindingFlags]'Static,NonPublic'
$centerCircle = $placementType.GetMethod('CenteredCirclePosition', $privateStatic)
$inkBounds = $assembly.GetType('DwellClicker+Indicator', $true).GetMethod('InkBounds', $privateStatic)
foreach($point in @([Drawing.Point]::new(0,0),[Drawing.Point]::new(3839,2159),[Drawing.Point]::new(-1920,-900),[Drawing.Point]::new(780,450))) {
    foreach($diameter in @(14,30,80,200)) {
        $size = [Drawing.Size]::new($diameter+12,$diameter+12)
        $location = $centerCircle.Invoke($null,@($size,$point))
        $circle = [Drawing.Rectangle]::new($location,$size)
        foreach($withArrow in @($false,$true)) {
            $frame = if($withArrow){[Drawing.Rectangle]::Union($circle,[Drawing.Rectangle]::new($point.X-2,$point.Y-2,24,30))}else{$circle}
            $ink = $inkBounds.Invoke($null,@($circle,$frame))
            Assert (($frame.Left+$ink.Left+$ink.Width/2) -eq $point.X -and ($frame.Top+$ink.Top+$ink.Height/2) -eq $point.Y) 'The rendered circle center must remain exactly at the pointer hotspot, including screen edges and fallback modes.'
        }
    }
}
Write-Output 'PASS circle centering: rendered arc/hotspot alignment at 4K edges, negative coordinates, small/large radii and both overlay layouts'
$raisePolicy=$assembly.GetType('ToolbarTopmostKeeper',$true).GetMethod('MayRaiseAfterTransition',$privateStatic)
foreach($monitor in @([Drawing.Rectangle]::new(0,0,3840,2160),[Drawing.Rectangle]::new(-3840,0,3840,2160),[Drawing.Rectangle]::new(0,-2160,3840,2160))){
    Assert (!$raisePolicy.Invoke($null,@($monitor,$monitor,$false))) 'Foreground transition must not reorder a foreign fullscreen game.'
    $borderless=[Drawing.Rectangle]::new($monitor.Left-1,$monitor.Top-1,$monitor.Width+2,$monitor.Height+2)
    Assert (!$raisePolicy.Invoke($null,@($borderless,$monitor,$false))) 'Borderless fullscreen must also avoid forced Z-order recovery.'
    $windowed=[Drawing.Rectangle]::new($monitor.Left+40,$monitor.Top+60,1000,700)
    Assert ($raisePolicy.Invoke($null,@($windowed,$monitor,$false))) 'Ordinary windowed apps retain one-shot toolbar recovery.'
    Assert ($raisePolicy.Invoke($null,@($monitor,$monitor,$true))) 'Owned foreground fixtures and popups retain their existing recovery behavior.'
}
Write-Output 'PASS fullscreen focus policy: no forced reorder over foreign 4K fullscreen/borderless windows; normal windowed recovery retained'
$overlayOrder=$assembly.GetType('OverlayZOrder',$true).GetMethod('IsBehind')
$overlay=[IntPtr]201;$osk=[IntPtr]202;$other=[IntPtr]203
foreach($case in @(
 @{Order=[IntPtr[]]@($other,$osk,$overlay);Raise=$true},
 @{Order=[IntPtr[]]@($overlay,$other,$osk);Raise=$false},
 @{Order=[IntPtr[]]@($other,$overlay);Raise=$false},
 @{Order=[IntPtr[]]@();Raise=$false}
)){
 $arguments=[object[]]::new(3);$arguments[0]=$overlay;$arguments[1]=$osk;$arguments[2]=$case.Order
 Assert ([bool]$overlayOrder.Invoke($null,$arguments) -eq $case.Raise) 'Only an OSK above the progress overlay should cause one nonactivating raise; an already-front circle must stay put.'
}
Assert (!$overlayOrder.Invoke($null,@($overlay,[IntPtr]::Zero,[IntPtr[]]@($osk,$overlay)))) 'Outside OSK, the new rule must not raise an overlay over games or other apps.'
Assert (!$overlayOrder.Invoke($null,@($overlay,$overlay,[IntPtr[]]@($overlay)))) 'An overlay cannot be its own protected target.'
Write-Output 'PASS OSK overlay ordering: covered circle raises, already-front circle stays put, no target means no raise'
Write-Output 'PASS automated checks; interactive OSK/game/UIAccess tests remain separate.'
