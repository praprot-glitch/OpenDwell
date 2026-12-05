[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $InnoSetupCompiler,
    [Parameter(Mandatory)][string] $PayloadDirectory,
    [Parameter(Mandatory)][string] $AppVersion,
    [Parameter(Mandatory)][string] $AppIcon,
    [Parameter(Mandatory)][string] $BuildInfoFile,
    [Parameter(Mandatory)][string] $WorkDirectory
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$projectRoot=[IO.Path]::GetFullPath($PSScriptRoot).TrimEnd('\')
$work=[IO.Path]::GetFullPath($WorkDirectory)
$allowedRoot=$projectRoot+'\obj\'
if (!$work.StartsWith($allowedRoot,[StringComparison]::OrdinalIgnoreCase)) {
    throw 'The payload fixture must stay inside this installer project obj directory.'
}
$testRoot=Join-Path $work ('fixture-'+[Guid]::NewGuid().ToString('N'))
$target=Join-Path $testRoot 'extracted'
New-Item -ItemType Directory -Path $testRoot -Force | Out-Null
$compiler=(Get-Item -LiteralPath $InnoSetupCompiler).FullName
$signature=Get-AuthenticodeSignature -LiteralPath $compiler
if($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch '(^|,\s*)CN=Pyrsys B\.V\.(,|$)') {
    throw 'Invalid official compiler signature.'
}
$arguments=@(('/DAppVersion='+$AppVersion),('/DAppFileVersion='+$AppVersion+'.0'),
    ('/DPayloadDir='+[IO.Path]::GetFullPath($PayloadDirectory)),('/DAppIcon='+[IO.Path]::GetFullPath($AppIcon)),
    ('/DBuildInfoFile='+[IO.Path]::GetFullPath($BuildInfoFile)),('/DTestTarget='+$target),
    '/DInstallerTest=1',('/O'+$testRoot),'/FOpenDwell-PayloadFixture',
    (Join-Path $projectRoot 'OpenDwell.iss'))
$preprocessed=@(& $compiler --preprocess @arguments)
if($LASTEXITCODE -ne 0){throw 'Cannot preprocess the workspace payload fixture.'}
$text=$preprocessed -join [Environment]::NewLine
foreach($required in @('PrivilegesRequired=lowest','Uninstallable=no','CreateUninstallRegKey=no',
    'CloseApplications=no','RestartApplications=no',('DefaultDirName='+$target))) {
    if(@($preprocessed | Where-Object { $_.Trim() -ceq $required }).Count -ne 1) {
        throw "The workspace payload fixture is missing its safety setting: $required"
    }
}
if($text -match '(?im)^\s*\[(Icons|Run|Registry|UninstallDelete|Tasks)\]' -or
    $text -match '\bRegDeleteValue\b') {
    throw 'The fixture must not contain shortcuts, application execution, registry cleanup or deletion sections.'
}
& $compiler /Qp @arguments
if($LASTEXITCODE -ne 0){throw 'Workspace payload fixture compilation failed.'}

function Get-StartupSnapshot {
    $key=[Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Software\Microsoft\Windows\CurrentVersion\Run')
    try { if($null -eq $key){return '<key missing>'}; return [string]$key.GetValue('OpenDwell','<value missing>') }
    finally {if($null -ne $key){$key.Dispose()}}
}
function Get-PreferenceSnapshot {
    $base=[Environment]::GetFolderPath([Environment+SpecialFolder]::LocalApplicationData)
    return @('OpenDwell.settings','OpenDwell.position') | ForEach-Object {
        $path=Join-Path $base $_
        if(Test-Path -LiteralPath $path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash}else{'<missing>'}
    }
}
$startupBefore=Get-StartupSnapshot
$preferencesBefore=@(Get-PreferenceSnapshot)
$registrationPaths=@(
    'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\OpenDwell.PayloadFixture_is1',
    'HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\OpenDwell.PayloadFixture_is1')
$registrationsBefore=@($registrationPaths | ForEach-Object {Test-Path -LiteralPath $_})
$log=Join-Path $testRoot 'fixture.log'
$fixture=Join-Path $testRoot 'OpenDwell-PayloadFixture.exe'
$process=Start-Process -FilePath $fixture -ArgumentList @('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/NOICONS',('/LOG="'+$log+'"')) -WindowStyle Hidden -PassThru
if(!$process.WaitForExit(25000)){throw 'Workspace payload fixture is still running; inspect it before continuing.'}
if($process.ExitCode -ne 0){throw ('Workspace payload fixture failed, exit '+$process.ExitCode)}

$expected=[ordered]@{}
foreach($file in Get-ChildItem -LiteralPath $PayloadDirectory -File){$expected[$file.Name]=$file.FullName}
$expected['BUILDINFO.json']=[IO.Path]::GetFullPath($BuildInfoFile)
$expected['INSTALLER-README.txt']=Join-Path $projectRoot 'INSTALLER-README.txt'
$actual=@(Get-ChildItem -LiteralPath $target -File)
if(@(Get-ChildItem -LiteralPath $target -Directory).Count -gt 0 -or
    @(Compare-Object @($expected.Keys | Sort-Object) @($actual.Name | Sort-Object)).Count -gt 0) {
    throw 'The extracted fixture does not contain exactly the expected payload and documentation.'
}
foreach($name in $expected.Keys){
    if((Get-FileHash -LiteralPath (Join-Path $target $name) -Algorithm SHA256).Hash -cne
       (Get-FileHash -LiteralPath $expected[$name] -Algorithm SHA256).Hash) {
        throw "Extracted file differs from its reviewed source: $name"
    }
}
if((Get-StartupSnapshot) -cne $startupBefore -or
    (@(Get-PreferenceSnapshot) -join '|') -cne ($preferencesBefore -join '|') -or
    ((@($registrationPaths | ForEach-Object {Test-Path -LiteralPath $_})) -join '|') -cne ($registrationsBefore -join '|')) {
    throw 'Startup, preferences, or Apps registration changed during the fixture check.'
}
$result=[ordered]@{Method='Separate workspace-only Inno payload fixture';Passed=$true;
    FilesVerified=$expected.Count;PreferencesUnchanged=$true;StartupUnchanged=$true;
    AppsRegistrationUnchanged=$true;NormalInstallerExecuted=$false;ApplicationLaunched=$false}
[IO.File]::WriteAllText((Join-Path $work 'payload-fixture-result.json'),($result|ConvertTo-Json))
Write-Output ('PASS workspace payload fixture: '+$expected.Count+' exact file hashes; preferences/startup/Apps registration unchanged; no app launch.')
