param([Parameter(Mandatory)][string]$BuildDirectory)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing,System.Windows.Forms
$a=[Reflection.Assembly]::LoadFile((Resolve-Path (Join-Path $BuildDirectory 'OpenDwell.exe')).Path)
function Assert($condition,$message){if(!$condition){throw $message}}
$placement=$a.GetType('ToolbarPlacement',$true)
$grid=$placement.GetMethod('Grid');$move=$placement.GetMethod('AfterMove')
foreach($area in @([Drawing.Rectangle]::new(0,0,3840,2112),[Drawing.Rectangle]::new(-1920,40,1920,1040),[Drawing.Rectangle]::new(0,0,1280,672))){
 for($row=0;$row -lt 3;$row++){for($col=0;$col -lt 3;$col++){
  $r=$grid.Invoke($null,@($area,$col,$row));$wide=$col -eq 1 -and $row -ne 1
  Assert ($r.Horizontal -eq $wide) "Only top/bottom center may be horizontal ($col,$row)."
  $size=if($wide){[Drawing.Size]::new(474,58)}else{[Drawing.Size]::new(64,428)}
  Assert ($area.Contains([Drawing.Rectangle]::new($r.Location,$size))) 'All toolbar buttons must fit inside the working area.'
  if($row -eq 2){Assert ($r.Location.Y+$size.Height -eq $area.Bottom) 'Bottom placement must stop immediately above the taskbar.'}
  if($col -eq 0){Assert ($r.Location.X -eq $area.Left) 'Left corner placement must stay left.'}
  if($wide){Assert ($r.Location.X -eq $area.Left+[math]::Floor(($area.Width-474)/2)) 'Horizontal toolbar must be centered.'}
 }}
 $free=[Drawing.Rectangle]::new($area.Left+180,$area.Top+80,64,428)
 $r=$move.Invoke($null,@($area,$free));Assert (!$r.Horizontal -and $r.Location -eq $free.Location) 'Free dragging must retain the chosen position.'
 foreach($size in @([Drawing.Size]::new(474,58),[Drawing.Size]::new(64,428))){
  foreach($left in @($area.Left,($area.Right-$size.Width))){
   $r=$move.Invoke($null,@($area,[Drawing.Rectangle]::new($left,$area.Bottom-$size.Height,$size.Width,$size.Height)))
   Assert (!$r.Horizontal -and $r.Location.Y+428 -eq $area.Bottom) 'Old horizontal corner preferences must migrate to vertical above the taskbar.'
  }
 }
}
Write-Output 'PASS all nine positions, 4K/negative coordinates, corner migration, taskbar clearance and free placement'
$dragType=$a.GetType('ToolbarDragState',$true);$drag=[Activator]::CreateInstance($dragType,$true)
$dragType.GetMethod('Begin').Invoke($drag,@([Drawing.Point]::new(310,210),[Drawing.Point]::new(300,200),[long]0))
Assert ($drag.Active -and !$dragType.GetMethod('ReadyToDrop').Invoke($drag,@([long]799,[int]800))) 'A drag must wait for the full dwell.'
$p=$dragType.GetMethod('Observe').Invoke($drag,@([Drawing.Point]::new(700,500),[long]600,[int]15))
Assert ($p -eq [Drawing.Point]::new(690,490) -and $drag.StillSince -eq 600) 'Movement must preserve the grip offset and restart the release countdown.'
Assert (!$dragType.GetMethod('ReadyToDrop').Invoke($drag,@([long]1399,[int]800))) 'A moving drag must not drop early.'
Assert ($dragType.GetMethod('ReadyToDrop').Invoke($drag,@([long]1400,[int]800))) 'A stationary dwell must drop the toolbar.'
$dragType.GetMethod('End').Invoke($drag,$null);Assert (!$drag.Active) 'Drop must release the internal drag.'
Write-Output 'PASS dwell toolbar drag: pointer offset, movement rearm, full dwell before drop, no global mouse input'
$exit=$a.GetType('DwellClicker',$true).GetMethod('ExitNeedsConfirmation',[Reflection.BindingFlags]'Static,NonPublic')
foreach($reason in [Enum]::GetValues([Windows.Forms.CloseReason])){
 Assert ($exit.Invoke($null,@($reason,$false)) -eq ($reason -eq [Windows.Forms.CloseReason]::UserClosing)) 'Only ordinary user exit should prompt.'
 Assert (!$exit.Invoke($null,@($reason,$true))) 'Confirmed exit must not prompt again.'
}
$shutdown=$a.GetType('ShutdownPolicy',$true)
Assert ($shutdown.GetField('Level').GetRawConstantValue() -eq 0x100) 'Dwell must use the last application shutdown range.'
Assert ($shutdown.GetField('Flags').GetRawConstantValue() -eq 1) 'Dwell must not introduce a shutdown retry dialog.'
Write-Output 'PASS exit confirmation policy and late shutdown settings; no actual shutdown initiated'
