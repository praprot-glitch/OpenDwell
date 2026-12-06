[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $Path,
    [switch] $RequireSigned,
    [switch] $RequireUIAccess,
    [switch] $ExpectUnelevatedUiAccess,
    [switch] $Store,
    [string] $ExpectedSignerSubject
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if ($ExpectUnelevatedUiAccess -and (!$RequireUIAccess -or $Store)) {
    throw 'ExpectUnelevatedUiAccess requires a desktop UIAccess release.'
}
$root = Split-Path -Parent $PSScriptRoot
$version = [IO.File]::ReadAllText((Join-Path $root 'VERSION')).Trim() + '.0'
$folder = (Resolve-Path -LiteralPath $Path).Path
if ($RequireSigned -and [string]::IsNullOrWhiteSpace($ExpectedSignerSubject)) {
    throw 'Signed release verification requires ExpectedSignerSubject from the approved SignPath certificate.'
}
$expectedFiles = @('OpenDwell.exe','OpenDwell-Startup.exe','LICENSE.txt','EULA.txt','README.md','PRIVACY.md','CODE_SIGNING.md','INSTALLATION.md','SECURITY.md','RELEASE_CHECKLIST.md')
$actualFiles = @(Get-ChildItem -LiteralPath $folder -File)
if (@(Get-ChildItem -LiteralPath $folder -Directory).Count -gt 0 -or
    @(Compare-Object ($expectedFiles | Sort-Object) ($actualFiles.Name | Sort-Object)).Count -gt 0) {
    throw 'Release must contain exactly the two executables and the eight documented text files, including EULA.txt.'
}
foreach ($name in @('OpenDwell.exe','OpenDwell-Startup.exe')) {
    $file = Get-Item -LiteralPath (Join-Path $folder $name)
    if ($file.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Release executables must be regular files.' }
    $info = $file.VersionInfo
    if ($info.ProductName -cne 'Open Dwell' -or $info.FileVersion -cne $version -or $info.ProductVersion -cne $version) {
        throw "Unexpected product/version metadata in $name."
    }
    # Read the embedded UTF-8 manifest without loading or running the application.
    $bytes = [IO.File]::ReadAllBytes($file.FullName)
    $text = [Text.Encoding]::UTF8.GetString($bytes)
    $executionMatches = [regex]::Matches($text, '<requestedExecutionLevel\b[^>]*>')
    if ($executionMatches.Count -ne 1) { throw "Expected one embedded execution manifest in $name." }
    $execution = $executionMatches[0].Value
    $expectedAccess = if ($name -eq 'OpenDwell.exe' -and $RequireUIAccess) { 'true' } else { 'false' }
    $expectedLevel = if ($name -eq 'OpenDwell.exe' -and !$Store -and !$ExpectUnelevatedUiAccess) { 'requireAdministrator' } else { 'asInvoker' }
    if ($execution -notmatch ('\buiAccess="' + $expectedAccess + '"') -or
        $execution -notmatch ('\blevel="' + $expectedLevel + '"')) {
        throw "Unexpected execution level/UIAccess in $name."
    }
    # Loading metadata does not call Main or construct the application's windows.
    $assembly = [Reflection.Assembly]::LoadFile($file.FullName)
    $runtime = $assembly.GetType('OpenDwellRuntime', $false)
    if ($Store -and $null -eq $runtime) { throw "Missing Store runtime adaptations in $name." }
    if ($null -ne $runtime) {
        $isStoreBuild = [bool]$runtime.GetProperty('IsStoreBuild').GetValue($null, $null)
        if ($isStoreBuild -ne [bool]$Store) { throw "Runtime build variant does not match verification mode in $name." }
        if ($Store -and [bool]$runtime.GetProperty('NativeCursorEnabled').GetValue($null, $null)) {
            throw "Store native-cursor recovery has not passed the packaged runtime gate in $name."
        }
    }
    # PE32+ and AMD64 are required for the native INPUT layout used by this build.
    $pe = [BitConverter]::ToInt32($bytes, 0x3c)
    if ($pe -lt 0 -or $pe + 26 -gt $bytes.Length -or
        [BitConverter]::ToUInt32($bytes, $pe) -ne 0x00004550 -or
        [BitConverter]::ToUInt16($bytes, $pe + 4) -ne 0x8664 -or
        [BitConverter]::ToUInt16($bytes, $pe + 24) -ne 0x20b) {
        throw "Expected an AMD64 PE32+ application in $name."
    }
    $signature = Get-AuthenticodeSignature -LiteralPath $file.FullName
    if ($RequireSigned) {
        if ($signature.Status -ne 'Valid' -or $null -eq $signature.SignerCertificate -or
            $signature.SignerCertificate.Subject -cne $ExpectedSignerSubject -or
            $null -eq $signature.TimeStamperCertificate) {
            throw "Missing/invalid/unexpected signature or timestamp in $name."
        }
    } elseif ($signature.Status -ne 'NotSigned') {
        throw "Expected an unsigned source-build artifact in $name."
    }
    [pscustomobject]@{File=$name;Product=$info.ProductName;Version=$info.FileVersion;
        UIAccess=$expectedAccess;ExecutionLevel=$expectedLevel;Store=[bool]$Store;Signature=$signature.Status.ToString();SHA256=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash}
}
