[CmdletBinding()]
param(
    [string] $RepositoryRoot=(Split-Path -Parent $PSScriptRoot),
    [string] $OutputDirectory=(Join-Path $PSScriptRoot 'out'),
    [string] $ToolchainDirectory=(Join-Path $PSScriptRoot 'obj\toolchain'),
    [switch] $ExperimentalUiAccess,
    [switch] $Production,
    [string] $PartnerCenterIdentityName,
    [string] $PublisherCN,
    [string] $PublisherDisplayName,
    [ValidateLength(1,256)][string] $AppDisplayName='Open Dwell',
    [ValidatePattern('\A(?:[0-9a-fA-F]{40})?\z')][string] $ExpectedCommit='',
    [version] $MaxVersionTested='10.0.19041.0'
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
if($env:OS -ne 'Windows_NT' -or [IntPtr]::Size -ne 8){throw 'Use 64-bit Windows PowerShell or PowerShell 7.'}
$root=(Resolve-Path -LiteralPath $RepositoryRoot).Path
$output=[IO.Path]::GetFullPath($OutputDirectory)
if($output.TrimEnd('\') -eq $root.TrimEnd('\')){throw 'Choose a separate package output directory.'}
$variant=if($ExperimentalUiAccess){'UIAccessExperimental'}else{'Baseline'}
if([string]::IsNullOrWhiteSpace($AppDisplayName) -or $AppDisplayName -match '[\r\n]'){throw 'Use a nonempty, single-line application display name.'}
$developmentNames=@('OpenDwell.Development.Unsigned','OpenDwell.Development.UIAccess.Unsigned')
if($Production){
    foreach($name in @('PartnerCenterIdentityName','PublisherCN','PublisherDisplayName')){
        $value=Get-Variable -Name $name -ValueOnly
        if([string]::IsNullOrWhiteSpace($value) -or $value -match '(?i)(placeholder|replace.?me|your[ _-](publisher|identity)|example\.)'){
            throw "A Partner Center candidate requires the actual $name value; placeholders are rejected."
        }
    }
    if($PartnerCenterIdentityName -notmatch '\A[A-Za-z0-9.-]{3,50}\z' -or $developmentNames -contains $PartnerCenterIdentityName){
        throw 'Use the exact reserved package Identity Name from Partner Center.'
    }
    if($PublisherCN -notmatch '\ACN=' -or $PublisherCN -match '[\r\n]') {throw 'Use the exact Publisher CN from Partner Center.'}
    [void][Security.Cryptography.X509Certificates.X500DistinguishedName]::new($PublisherCN)
    $identityName=$PartnerCenterIdentityName;$publisher=$PublisherCN;$publisherDisplay=$PublisherDisplayName
    $identityKind='Partner Center values supplied by the caller; not verified against an account'
}else{
    if($PartnerCenterIdentityName -or $PublisherCN -or $PublisherDisplayName){throw 'Partner Center values require explicit -Production; do not partially override a development identity.'}
    $identityName=if($ExperimentalUiAccess){$developmentNames[1]}else{$developmentNames[0]}
    $publisher='CN=OpenDwell Development Placeholder';$publisherDisplay='Open Dwell development placeholder'
    $identityKind='Explicit development placeholder; not a reserved Store identity'
}
if($MaxVersionTested -lt [version]'10.0.19041.0' -or $MaxVersionTested.Revision -ne 0){
    throw 'MaxVersionTested must be a four-part Windows version at least 10.0.19041.0 with revision zero.'
}
$baseCommit=(& git -C $root rev-parse HEAD).Trim()
if($LASTEXITCODE -ne 0 -or $baseCommit -notmatch '\A[0-9a-f]{40}\z'){throw 'Cannot determine the source base commit.'}
if($ExpectedCommit -and $baseCommit -cne $ExpectedCommit.ToLowerInvariant()){throw 'Unexpected source base commit.'}
$status=@(& git -C $root status --porcelain --untracked-files=all)
if($LASTEXITCODE -ne 0){throw 'Cannot determine working-tree status.'}
$dirty=$status.Count -gt 0
if($Production -and $dirty){throw 'Commit and review all source changes before building a Partner Center candidate.'}
New-Item -ItemType Directory -Path $output -Force | Out-Null
$work=Join-Path $PSScriptRoot ('obj\'+[Guid]::NewGuid().ToString('N'))
$snapshot=Join-Path $work 'source';$build=Join-Path $work 'build';$content=Join-Path $work 'content'
New-Item -ItemType Directory -Path $snapshot,$content -Force | Out-Null
# Snapshot tracked and untracked, non-ignored source. A development package records
# dirty state and every copied hash instead of pretending it came from clean CI.
$sourcePaths=@(& git -C $root ls-files --cached --others --exclude-standard)
if($LASTEXITCODE -ne 0){throw 'Cannot enumerate source files.'}
$sourceHashes=@(foreach($relative in ($sourcePaths|Sort-Object -Unique)){
    $sourcePath=[IO.Path]::GetFullPath((Join-Path $root $relative))
    $destination=[IO.Path]::GetFullPath((Join-Path $snapshot $relative))
    if(!$sourcePath.StartsWith($root+'\',[StringComparison]::OrdinalIgnoreCase) -or
       !$destination.StartsWith($snapshot+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Invalid source path.'}
    $file=Get-Item -LiteralPath $sourcePath
    if($file.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Build source must not contain links.'}
    $hash=(Get-FileHash -LiteralPath $sourcePath -Algorithm SHA256).Hash
    New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force | Out-Null
    Copy-Item -LiteralPath $sourcePath -Destination $destination
    if((Get-FileHash -LiteralPath $destination).Hash -cne $hash -or (Get-FileHash -LiteralPath $sourcePath).Hash -cne $hash){throw 'Source changed while taking the build snapshot; retry after edits finish.'}
    [ordered]@{File=$relative.Replace('\','/');SHA256=$hash}
})
$version=([IO.File]::ReadAllText((Join-Path $snapshot 'VERSION'))).Trim()
if($version -notmatch '\A\d{1,5}\.\d{1,5}\.\d{1,5}\z'){throw 'Invalid source VERSION.'}
$packageVersion=[version]($version+'.0')
if($packageVersion.Revision -ne 0){throw 'Microsoft Store reserves the fourth version component; it must be zero.'}
& (Join-Path $snapshot 'scripts\Build.ps1') -OutputDirectory $build -Store -UiAccess:$ExperimentalUiAccess
& (Join-Path $snapshot 'scripts\Test.ps1') -BuildDirectory $build
$verified=@(& (Join-Path $snapshot 'scripts\Verify-Release.ps1') -Path $build -Store -RequireUIAccess:$ExperimentalUiAccess)
if($verified.Count -ne 2){throw 'Expected verification results for the source build.'}
$sourceText=[IO.File]::ReadAllText((Join-Path $snapshot 'src\DwellClicker.cs'))
if($sourceText -notmatch '\bbool\s+enabled\s*=\s*false\b'){throw 'The source must explicitly initialize dwell clicking OFF.'}
# Only the main executable is packaged. The desktop RunAs startup helper is excluded.
foreach($name in @('OpenDwell.exe','LICENSE.txt','PRIVACY.md','SECURITY.md','CODE_SIGNING.md')){
    Copy-Item -LiteralPath (Join-Path $build $name) -Destination (Join-Path $content $name)
}
Copy-Item -LiteralPath (Join-Path $snapshot 'store\PACKAGE-README.md') -Destination (Join-Path $content 'README.md')
Copy-Item -LiteralPath (Join-Path $snapshot 'store\INSTALLATION.md') -Destination (Join-Path $content 'INSTALLATION.md')
$assets=Join-Path $content 'Assets'
& (Join-Path $snapshot 'store\New-StoreAssets.ps1') -InputImage (Join-Path $snapshot 'assets\icon-preview.png') -OutputDirectory $assets
[xml]$manifest=[IO.File]::ReadAllText((Join-Path $snapshot 'store\AppxManifest.template.xml'))
$namespaces=[Xml.XmlNamespaceManager]::new($manifest.NameTable)
$foundation='http://schemas.microsoft.com/appx/manifest/foundation/windows10'
$restricted='http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities'
$namespaces.AddNamespace('p',$foundation)
$identity=$manifest.SelectSingleNode('/p:Package/p:Identity',$namespaces)
$identity.SetAttribute('Name',$identityName);$identity.SetAttribute('Publisher',$publisher);$identity.SetAttribute('Version',$packageVersion.ToString())
$manifest.SelectSingleNode('/p:Package/p:Properties/p:PublisherDisplayName',$namespaces).InnerText=$publisherDisplay
$manifest.SelectSingleNode('/p:Package/p:Properties/p:DisplayName',$namespaces).InnerText=$AppDisplayName
$manifest.SelectSingleNode("//*[local-name()='VisualElements']").SetAttribute('DisplayName',$AppDisplayName)
$manifest.SelectSingleNode("//*[local-name()='StartupTask']").SetAttribute('DisplayName',$AppDisplayName)
$manifest.SelectSingleNode('/p:Package/p:Dependencies/p:TargetDeviceFamily',$namespaces).SetAttribute('MaxVersionTested',$MaxVersionTested.ToString())
if($ExperimentalUiAccess){
    $capability=$manifest.CreateElement('rescap','Capability',$restricted);$capability.SetAttribute('Name','uiAccess')
    [void]$manifest.SelectSingleNode('/p:Package/p:Capabilities',$namespaces).AppendChild($capability)
}
$manifest.Save((Join-Path $content 'AppxManifest.xml'))
$tools=& (Join-Path $snapshot 'store\Get-SdkBuildTools.ps1') -ToolchainDirectory $ToolchainDirectory
$makeappx=$tools.MakeAppxPath
$signature=Get-AuthenticodeSignature -LiteralPath $makeappx
if($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch '(^|,\s*)O=Microsoft Corporation(,|$)'){throw 'MakeAppx signature changed before use.'}
$runtimeAssembly=[Reflection.Assembly]::LoadFile((Resolve-Path (Join-Path $build 'OpenDwell.exe')).Path)
$runtime=$runtimeAssembly.GetType('OpenDwellRuntime',$true)
if(!$runtime.GetProperty('IsStoreBuild').GetValue($null) -or $runtime.GetProperty('NativeCursorEnabled').GetValue($null)){
    throw 'Store runtime guards are missing or native cursor mutation is enabled.'
}
$info=[ordered]@{
    Product='Open Dwell';PackageVersion=$packageVersion.ToString();Variant=$variant
    AppDisplayName=$AppDisplayName
    IdentityName=$identityName;Publisher=$publisher;PublisherDisplayName=$publisherDisplay;IdentityStatus=$identityKind
    SourceRepository='https://github.com/praprot-glitch/OpenDwell';SourceBaseCommit=$baseCommit;SourceWorkingTreeDirty=$dirty
    SourceFiles=$sourceHashes;BuildOrigin='Local source snapshot; no CI provenance claim'
    StoreAccountChecked=$false;StoreApproval=$false;WackTested=$false;PackageInstalled=$false;Authenticode='Unsigned'
    MainExecutionLevel='asInvoker';Capabilities=if($ExperimentalUiAccess){@('runFullTrust','uiAccess')}else{@('runFullTrust')}
    StartupTask=[ordered]@{Id='OpenDwellStartup';Enabled=$false;ControlledBy='Windows Startup apps settings'}
    ClickingStartsOff=$true;NativeCursorEnabled=$false;OskOverlayMayBeOccluded=$true
    Compatibility='Packaged runtime, startup, OSK and games still require interactive validation. UIAccess is experimental.'
    Toolchain=[ordered]@{SdkPackage=$tools.SdkPackage;SdkVersion=$tools.SdkVersion;PackageSHA512=$tools.PackageSHA512;
        NuGetVersion=$tools.NuGetVersion;NuGetSHA256=$tools.NuGetSHA256;MakeAppxSHA256=$tools.MakeAppxSHA256;MakeAppxSigner=$tools.MakeAppxSigner}
    IconSource='assets/icon-preview.png';IconSourceSHA256=(Get-FileHash -LiteralPath (Join-Path $snapshot 'assets\icon-preview.png')).Hash
    MinVersion='10.0.19041.0';MaxVersionTestedDeclaration=$MaxVersionTested.ToString();InteractiveOsMatrixTested=$false
    PayloadFiles=@(Get-ChildItem -LiteralPath $content -Recurse -File | Sort-Object FullName | ForEach-Object {
        [ordered]@{File=$_.FullName.Substring($content.Length+1).Replace('\','/');Size=$_.Length;SHA256=(Get-FileHash -LiteralPath $_.FullName).Hash}
    })
    PayloadInventoryExcludes=@('STORE-BUILDINFO.json (self-reference)','SDK-generated package footprint files')
}
[IO.File]::WriteAllText((Join-Path $content 'STORE-BUILDINFO.json'),($info|ConvertTo-Json -Depth 9))
$prefix=if($Production){'OpenDwell-PartnerCenterCandidate'}else{'OpenDwell-Development'}
$suffix=if($ExperimentalUiAccess){'-uiaccess-experimental'}else{'-baseline'}
$name=$prefix+'-'+$packageVersion.ToString()+'-x64'+$suffix+'.msix'
$package=Join-Path $output $name
& $makeappx pack /d $content /p $package /h SHA256 /o
if($LASTEXITCODE -ne 0){throw 'MakeAppx package creation or semantic validation failed.'}
& (Join-Path $snapshot 'store\Verify-StorePackage.ps1') -PackagePath $package -ExpectedContentDirectory $content `
    -MakeAppxPath $makeappx -WorkDirectory $work -ExperimentalUiAccess:$ExperimentalUiAccess -DevelopmentIdentity:(!$Production)
$packageHash=(Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText(($package+'.sha256'),$packageHash+'  '+$name+[Environment]::NewLine)
[IO.File]::WriteAllText(($package+'.buildinfo.json'),($info|ConvertTo-Json -Depth 9))
Write-Output "Built unsigned, uninstalled $variant package: $package"
Write-Output "SHA256: $packageHash"
Write-Output 'No Store account, submission, signing, certificate trust, package registration or installation was performed.'
