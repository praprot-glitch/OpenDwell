[CmdletBinding()]
param(
    [string] $OutputDirectory = 'dist',
    [switch] $UiAccess,
    [switch] $UiAccessAsInvoker,
    [switch] $Store
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT') { throw 'Build Open Dwell on 64-bit Windows with .NET Framework 4.8.' }
if ($UiAccessAsInvoker -and (!$UiAccess -or $Store)) { throw 'UiAccessAsInvoker requires a desktop UIAccess build.' }
$root = Split-Path -Parent $PSScriptRoot
$version = [IO.File]::ReadAllText((Join-Path $root 'VERSION')).Trim()
if ($version -notmatch '\A\d{1,5}\.\d{1,5}\.\d{1,5}\z' -or
    @($version.Split('.') | Where-Object { [int]$_ -gt 65534 }).Count -gt 0) {
    throw 'VERSION must contain three numeric components from 0 to 65534.'
}
$fileVersion = "$version.0"
$out = if ([IO.Path]::IsPathRooted($OutputDirectory)) {
    [IO.Path]::GetFullPath($OutputDirectory)
} else { [IO.Path]::GetFullPath((Join-Path $root $OutputDirectory)) }
if ($out.TrimEnd('\') -eq $root.TrimEnd('\') -or
    (Test-Path -LiteralPath (Join-Path $out 'DwellClicker.cs'))) {
    throw 'Choose a separate output directory, not a source directory.'
}
New-Item -ItemType Directory -Path $out -Force | Out-Null
$obj = Join-Path $root ('obj\' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $obj -Force | Out-Null
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
if (!(Test-Path -LiteralPath $compiler)) { throw 'The 64-bit .NET Framework C# compiler is missing.' }
$versionSource = Join-Path $obj 'VersionInfo.cs'
[IO.File]::WriteAllText($versionSource, @"
using System.Reflection;
[assembly: AssemblyVersion("$fileVersion")]
[assembly: AssemblyFileVersion("$fileVersion")]
[assembly: AssemblyInformationalVersion("$fileVersion")]
"@)

function Write-Manifest([string] $Source, [string] $Destination, [bool] $Accessibility, [string] $ExecutionLevel) {
    [xml] $manifest = [IO.File]::ReadAllText((Join-Path $root $Source))
    $identity = $manifest.SelectSingleNode("//*[local-name()='assemblyIdentity'][1]")
    $identity.SetAttribute('version', $fileVersion)
    $execution = $manifest.SelectSingleNode("//*[local-name()='requestedExecutionLevel']")
    $execution.SetAttribute('uiAccess', $Accessibility.ToString().ToLowerInvariant())
    $execution.SetAttribute('level', $ExecutionLevel)
    $manifest.Save($Destination)
}
$mainManifest = Join-Path $obj 'OpenDwell.manifest'
$startupManifest = Join-Path $obj 'OpenDwell-Startup.manifest'
$mainExecutionLevel = if ($Store -or $UiAccessAsInvoker) { 'asInvoker' } else { 'requireAdministrator' }
Write-Manifest 'src\OpenDwell.manifest' $mainManifest ([bool]$UiAccess) $mainExecutionLevel
Write-Manifest 'src\OpenDwell-Startup.manifest' $startupManifest $false 'asInvoker'
$references = @('System.dll','System.Core.dll','System.Windows.Forms.dll','System.Drawing.dll',
    'WPF\UIAutomationClient.dll','WPF\UIAutomationTypes.dll','WPF\WindowsBase.dll')
$referenceArguments = @($references | ForEach-Object {
    $reference = Join-Path $framework $_
    if (!(Test-Path -LiteralPath $reference)) { throw "Missing .NET Framework reference: $_" }
    '/reference:' + $reference
})
$common = @('/nologo','/noconfig','/target:winexe','/platform:x64','/optimize+',
    ('/win32icon:' + (Join-Path $root 'assets\OpenDwell.ico')))
$sharedSources = @((Join-Path $root 'src\AssemblyInfo.cs'), (Join-Path $root 'src\RuntimeEnvironment.cs'), $versionSource)
$storeArguments = @()
if ($Store) { $storeArguments += '/define:STORE_BUILD' }
& $compiler @common @referenceArguments @storeArguments "/win32manifest:$mainManifest" ('/out:' + (Join-Path $out 'OpenDwell.exe')) @sharedSources (Join-Path $root 'src\DwellClicker.cs')
if ($LASTEXITCODE -ne 0) { throw 'Main application compilation failed.' }
$launcherDefine = if ($Store) { '/define:STARTUP_LAUNCHER;STORE_BUILD' } else { '/define:STARTUP_LAUNCHER' }
if ($UiAccessAsInvoker) { $launcherDefine += ';UIACCESS_ASINVOKER' }
& $compiler @common @referenceArguments $launcherDefine "/win32manifest:$startupManifest" ('/out:' + (Join-Path $out 'OpenDwell-Startup.exe')) @sharedSources (Join-Path $root 'src\StartupLauncher.cs')
if ($LASTEXITCODE -ne 0) { throw 'Startup launcher compilation failed.' }
foreach ($file in @('LICENSE.txt','EULA.txt','PRIVACY.md','SECURITY.md')) {
    Copy-Item -LiteralPath (Join-Path $root $file) -Destination (Join-Path $out $file) -Force
}
Copy-Item -LiteralPath (Join-Path $root 'packaging\README.md') -Destination (Join-Path $out 'README.md') -Force
$policy = [IO.File]::ReadAllText((Join-Path $root 'CODE_SIGNING.md')).Replace('docs/RELEASE_CHECKLIST.md','RELEASE_CHECKLIST.md')
[IO.File]::WriteAllText((Join-Path $out 'CODE_SIGNING.md'), $policy)
Copy-Item -LiteralPath (Join-Path $root 'docs\INSTALLATION.md') -Destination (Join-Path $out 'INSTALLATION.md') -Force
$installation = [IO.File]::ReadAllText((Join-Path $out 'INSTALLATION.md')).Replace('../PRIVACY.md','PRIVACY.md')
[IO.File]::WriteAllText((Join-Path $out 'INSTALLATION.md'), $installation)
$checklist = [IO.File]::ReadAllText((Join-Path $root 'docs\RELEASE_CHECKLIST.md')).Replace('../CODE_SIGNING.md','CODE_SIGNING.md')
[IO.File]::WriteAllText((Join-Path $out 'RELEASE_CHECKLIST.md'), $checklist)
Write-Output "Built Open Dwell $fileVersion (Store=$([bool]$Store), ExecutionLevel=$mainExecutionLevel, UIAccess=$([bool]$UiAccess)) in $out"
Write-Output 'This local build is unsigned. UIAccess builds require a valid signature and protected installation before launch.'
