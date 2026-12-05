[CmdletBinding()]
param([string] $BuildDirectory = 'dist')
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT' -or [IntPtr]::Size -ne 8) { throw 'Tests require 64-bit Windows PowerShell or PowerShell 7.' }
$assembly = [Reflection.Assembly]::LoadFile((Resolve-Path -LiteralPath (Join-Path $BuildDirectory 'OpenDwell.exe')).Path)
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
Write-Output 'PASS automated checks; interactive OSK/game/UIAccess tests remain separate.'
