[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $RepositoryRoot,
    [Parameter(Mandatory)][string] $InnoSetupCompiler,
    [string] $OutputDirectory = (Join-Path $PSScriptRoot 'out'),
    [ValidatePattern('\A(?:[0-9a-fA-F]{40})?\z')][string] $ExpectedCommit = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT' -or [IntPtr]::Size -ne 8) {
    throw 'Build on x64 Windows with 64-bit PowerShell and .NET Framework 4.8.'
}
$projectRoot = [IO.Path]::GetFullPath($PSScriptRoot)
$repository = (Resolve-Path -LiteralPath $RepositoryRoot).Path
$compiler = (Get-Item -LiteralPath $InnoSetupCompiler).FullName
$output = [IO.Path]::GetFullPath($OutputDirectory)
if ($output.TrimEnd('\') -eq $repository.TrimEnd('\') -or
    $output.TrimEnd('\') -eq $projectRoot.TrimEnd('\')) {
    throw 'Choose a separate output directory, not the repository or installer-source root.'
}
if ([IO.Path]::GetFileName($compiler) -cne 'ISCC.exe') { throw 'Supply the official Inno Setup ISCC.exe compiler.' }
$compilerSignature = Get-AuthenticodeSignature -LiteralPath $compiler
if ($compilerSignature.Status -ne 'Valid' -or
    $null -eq $compilerSignature.SignerCertificate -or
    $compilerSignature.SignerCertificate.Subject -notmatch '(^|,\s*)CN=Pyrsys B\.V\.(,|$)') {
    throw 'The Inno Setup compiler must have the expected valid official-publisher signature.'
}
$compilerVersion = (& $compiler --version).Trim()
if ($LASTEXITCODE -ne 0 -or $compilerVersion -notmatch '\A7\.\d+\.\d+\z') {
    throw 'This installer project requires a reviewed Inno Setup 7 compiler.'
}

$revision = (& git -C $repository rev-parse --verify HEAD).Trim()
if ($LASTEXITCODE -ne 0 -or $revision -notmatch '\A[0-9a-f]{40}\z') { throw 'Cannot identify the source Git revision.' }
if ($ExpectedCommit -and $revision -cne $ExpectedCommit.ToLowerInvariant()) { throw 'Source revision differs from the reviewed commit.' }
$dirty = @(& git -C $repository status --porcelain --untracked-files=no)
if ($LASTEXITCODE -ne 0 -or $dirty.Count -gt 0) { throw 'Commit or discard tracked changes before building a release installer.' }
$sourceTree = (& git -C $repository rev-parse 'HEAD^{tree}').Trim()
if ($LASTEXITCODE -ne 0) { throw 'Cannot identify the source Git tree.' }

New-Item -ItemType Directory -Path $output -Force | Out-Null
$workDirectory = Join-Path $projectRoot ('obj\' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $workDirectory -Force | Out-Null
$sourceArchive = Join-Path $workDirectory 'source.zip'
$source = Join-Path $workDirectory 'source'
$payload = Join-Path $workDirectory 'payload'
& git -C $repository archive --format=zip "--output=$sourceArchive" HEAD
if ($LASTEXITCODE -ne 0) { throw 'Could not archive the reviewed source commit.' }
Expand-Archive -LiteralPath $sourceArchive -DestinationPath $source
$version = [IO.File]::ReadAllText((Join-Path $source 'VERSION')).Trim()
if ($version -notmatch '\A\d{1,5}\.\d{1,5}\.\d{1,5}\z') { throw 'Invalid source VERSION.' }
$fileVersion = $version + '.0'

# Compile the normal administrator build. Do not pass -UiAccess.
& (Join-Path $source 'scripts\Build.ps1') -OutputDirectory $payload
& (Join-Path $source 'scripts\Test.ps1') -BuildDirectory $payload
$verification = @(& (Join-Path $source 'scripts\Verify-Release.ps1') -Path $payload)
if ($verification.Count -ne 2 -or @($verification | Where-Object { $_.UIAccess -cne 'false' -or $_.Signature -cne 'NotSigned' }).Count -gt 0) {
    throw 'Installer payload must be the verified unsigned, non-UIAccess administrator build.'
}

$installerFiles = @('OpenDwell.iss','Build-Installer.ps1','Test-Installer.ps1','InfoBefore.txt','INSTALLER-README.txt','README.md')
$installerSourceHashes = @($installerFiles | ForEach-Object {
    $file = Get-Item -LiteralPath (Join-Path $projectRoot $_)
    [ordered]@{File=$file.Name;SHA256=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash}
})
$payloadHashes = @(Get-ChildItem -LiteralPath $payload -File | Sort-Object Name | ForEach-Object {
    [ordered]@{File=$_.Name;Size=$_.Length;SHA256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash}
})
$buildInfo = [ordered]@{
    Product='Open Dwell';Version=$version;FileVersion=$fileVersion
    SourceRepository='https://github.com/praprot-glitch/OpenDwell'
    SourceCommit=$revision;SourceTree=$sourceTree
    SourceArchiveSHA256=(Get-FileHash -LiteralPath $sourceArchive -Algorithm SHA256).Hash
    SourceTrackedChanges=$false
    BuildOrigin='Local compilation from the archived public Git source commit; not a downloaded CI binary'
    BuiltAtUtc=[DateTime]::UtcNow.ToString('o')
    Configuration='Administrator';UIAccess=$false;Authenticode='NotSigned'
    AutomatedChecks=@('Private/pure application tests','Product/version and AMD64 metadata','Default non-UIAccess manifest','Unsigned payload status')
    InteractiveInstallerTested=$false
    WorkspacePayloadFixtureTested=$false
    Compiler=[ordered]@{
        Name='Inno Setup';Version=$compilerVersion;Publisher=$compilerSignature.SignerCertificate.Subject
        Signature=$compilerSignature.Status.ToString()
        SHA256=(Get-FileHash -LiteralPath $compiler -Algorithm SHA256).Hash
    }
    InstallerSources=$installerSourceHashes
    Payload=$payloadHashes
}
$buildInfoPath = Join-Path $workDirectory 'BUILDINFO.json'
[IO.File]::WriteAllText($buildInfoPath, ($buildInfo | ConvertTo-Json -Depth 8))

$icon = Join-Path $source 'assets\OpenDwell.ico'
$script = Join-Path $projectRoot 'OpenDwell.iss'
& (Join-Path $projectRoot 'Test-Installer.ps1') -InnoSetupCompiler $compiler `
    -PayloadDirectory $payload -AppVersion $version -AppIcon $icon `
    -BuildInfoFile $buildInfoPath -WorkDirectory $workDirectory
$buildInfo.WorkspacePayloadFixtureTested=$true
[IO.File]::WriteAllText($buildInfoPath, ($buildInfo | ConvertTo-Json -Depth 8))
$compilerArguments = @('/Qp',('/DAppVersion=' + $version),('/DAppFileVersion=' + $fileVersion),
    ('/DPayloadDir=' + $payload),('/DAppIcon=' + $icon),('/DBuildInfoFile=' + $buildInfoPath),
    ('/O' + $output),$script)
& $compiler @compilerArguments
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup compilation failed.' }

$setupName = 'OpenDwell-Setup-' + $version + '.exe'
$setup = Get-Item -LiteralPath (Join-Path $output $setupName)
$setupSignature = Get-AuthenticodeSignature -LiteralPath $setup.FullName
if ($setupSignature.Status -ne 'NotSigned') { throw 'Unexpected installer signature state; review before publishing.' }
$setupInfo = $setup.VersionInfo
if ($setupInfo.ProductName.Trim() -cne 'Open Dwell' -or $setupInfo.FileVersion.Trim() -cne $fileVersion) {
    throw 'Unexpected installer product/version metadata.'
}
$setupBytes = [IO.File]::ReadAllBytes($setup.FullName)
$setupText = [Text.Encoding]::UTF8.GetString($setupBytes)
$setupManifest = [regex]::Matches($setupText, '<requestedExecutionLevel\b[^>]*>')
if ($setupManifest.Count -ne 1 -or $setupManifest[0].Value -notmatch '\blevel="asInvoker"' -or
    $setupManifest[0].Value -notmatch '\buiAccess="false"') {
    throw 'Expected the standard Inno Setup bootstrap manifest without UIAccess.'
}
# Inno's bootstrap starts asInvoker; its engine requests elevation according to
# PrivilegesRequired. The application executable independently requires admin.
if ([IO.File]::ReadAllText($script) -notmatch '(?m)^PrivilegesRequired=admin\s*$') {
    throw 'The installer must require ordinary administrator installation.'
}
$pe = [BitConverter]::ToInt32($setupBytes,0x3c)
if ([BitConverter]::ToUInt32($setupBytes,$pe) -ne 0x00004550 -or
    [BitConverter]::ToUInt16($setupBytes,$pe+4) -ne 0x8664) {
    throw 'Expected an x64 installer bootstrap.'
}

Copy-Item -LiteralPath $buildInfoPath -Destination (Join-Path $output 'BUILDINFO.json') -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'INSTALLER-README.txt') -Destination (Join-Path $output 'INSTALLER-README.txt') -Force
$sourcePackage = Join-Path $output 'OpenDwell-Installer-Source.zip'
Compress-Archive -LiteralPath @($installerFiles | ForEach-Object {Join-Path $projectRoot $_}) -DestinationPath $sourcePackage -Force
$checksums = foreach ($name in @($setupName,'BUILDINFO.json','INSTALLER-README.txt','OpenDwell-Installer-Source.zip')) {
    (Get-FileHash -LiteralPath (Join-Path $output $name) -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + $name
}
[IO.File]::WriteAllLines((Join-Path $output 'SHA256SUMS.txt'), $checksums)
[IO.File]::WriteAllText((Join-Path $output ($setupName+'.sha256')), $checksums[0]+[Environment]::NewLine)
Write-Output "Built unsigned installer: $($setup.FullName)"
Write-Output "Source commit: $revision"
Write-Output ('Installer SHA256: ' + (Get-FileHash -LiteralPath $setup.FullName -Algorithm SHA256).Hash)
Write-Output 'No application installation, uninstallation, GUI launch, or publication was performed.'
