[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $PackagePath,
    [Parameter(Mandatory)][string] $ExpectedContentDirectory,
    [Parameter(Mandatory)][string] $MakeAppxPath,
    [Parameter(Mandatory)][string] $WorkDirectory,
    [switch] $ExperimentalUiAccess,
    [switch] $DevelopmentIdentity
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
function Assert([bool] $Condition,[string] $Message){if(!$Condition){throw $Message}}
$package=(Get-Item -LiteralPath $PackagePath).FullName
$content=(Resolve-Path -LiteralPath $ExpectedContentDirectory).Path
$work=[IO.Path]::GetFullPath($WorkDirectory)
$storeRoot=[IO.Path]::GetFullPath($PSScriptRoot).TrimEnd('\')
# A copied source snapshot may invoke this verifier for its parent's work folder;
# require the work path to be under the actual project store/obj tree in either case.
Assert ($work -match '[\\/]store[\\/]obj[\\/][0-9a-f]{32}\z') 'Use a fresh store/obj/<GUID> work directory for verification.'
$unpacked=Join-Path $work ('unpacked-'+[Guid]::NewGuid().ToString('N'))
$toolSignature=Get-AuthenticodeSignature -LiteralPath $MakeAppxPath
Assert ($toolSignature.Status -eq 'Valid' -and $toolSignature.SignerCertificate.Subject -match '(^|,\s*)O=Microsoft Corporation(,|$)') 'MakeAppx must have a valid Microsoft signature.'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive=[IO.Compression.ZipFile]::OpenRead($package)
try{
    Assert (@($archive.Entries | Where-Object FullName -eq 'AppxSignature.p7x').Count -eq 0) 'This preparation must remain unsigned.'
    Assert (@($archive.Entries | Where-Object FullName -eq 'AppxBlockMap.xml').Count -eq 1) 'The package must contain a block map.'
    foreach($entry in $archive.Entries){
        $target=[IO.Path]::GetFullPath((Join-Path $unpacked $entry.FullName))
        Assert ($target.StartsWith($unpacked+'\',[StringComparison]::OrdinalIgnoreCase)) 'Invalid package extraction path.'
    }
}finally{$archive.Dispose()}
& $MakeAppxPath unpack /p $package /d $unpacked /o
if($LASTEXITCODE -ne 0){throw 'MakeAppx unpack validation failed.'}
$footprints=@('AppxBlockMap.xml','[Content_Types].xml','AppxMetadata/CodeIntegrity.cat')
$expected=@(Get-ChildItem -LiteralPath $content -Recurse -File | ForEach-Object {$_.FullName.Substring($content.Length+1).Replace('\','/')})
$actual=@(Get-ChildItem -LiteralPath $unpacked -Recurse -File | ForEach-Object {$_.FullName.Substring($unpacked.Length+1).Replace('\','/')})
$allowed=@('AppxManifest.xml','OpenDwell.exe','LICENSE.txt','PRIVACY.md','SECURITY.md','CODE_SIGNING.md',
    'README.md','INSTALLATION.md','STORE-BUILDINFO.json','Assets/Square44x44Logo.png',
    'Assets/Square150x150Logo.png','Assets/StoreLogo.png','Assets/Wide310x150Logo.png')
Assert (@(Compare-Object ($allowed|Sort-Object) ($expected|Sort-Object) -CaseSensitive).Count -eq 0) 'Expected content must match the independent fixed 13-file package allowlist.'
$actualContent=@($actual|Where-Object {$_ -notin $footprints})
Assert (@(Compare-Object ($allowed|Sort-Object) ($actualContent|Sort-Object) -CaseSensitive).Count -eq 0) 'Package content must match the independent fixed 13-file allowlist.'
$extra=@($actual | Where-Object {$_ -notin $expected -and $_ -notin $footprints})
Assert ($extra.Count -eq 0) ('Unexpected package files: '+($extra -join ', '))
foreach($relative in $expected){
    Assert ($actual -contains $relative) "Missing packaged file: $relative"
    Assert ((Get-FileHash -LiteralPath (Join-Path $content $relative)).Hash -ceq
        (Get-FileHash -LiteralPath (Join-Path $unpacked $relative)).Hash) "Packaged file hash differs: $relative"
}
Assert (@($actual | Where-Object {$_ -match '(?i)\.exe$'}).Count -eq 1 -and $actual -contains 'OpenDwell.exe') 'Package only the primary application, without the desktop RunAs helper.'
[xml]$manifest=Get-Content -LiteralPath (Join-Path $unpacked 'AppxManifest.xml') -Raw
[xml]$expectedManifest=Get-Content -LiteralPath (Join-Path $content 'AppxManifest.xml') -Raw
$manager=[Xml.XmlNamespaceManager]::new($manifest.NameTable)
$manager.AddNamespace('p','http://schemas.microsoft.com/appx/manifest/foundation/windows10')
$manager.AddNamespace('uap','http://schemas.microsoft.com/appx/manifest/uap/windows10')
$manager.AddNamespace('uap10','http://schemas.microsoft.com/appx/manifest/uap/windows10/10')
$manager.AddNamespace('desktop','http://schemas.microsoft.com/appx/manifest/desktop/windows10')
$manager.AddNamespace('rescap','http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities')
$identity=$manifest.SelectSingleNode('/p:Package/p:Identity',$manager)
$expectedIdentity=$expectedManifest.Package.Identity
foreach($attribute in @('Name','Publisher','Version','ProcessorArchitecture')){
    Assert ($identity.GetAttribute($attribute) -ceq $expectedIdentity.GetAttribute($attribute)) "Identity changed during packaging: $attribute"
}
$version=[version]$identity.Version
Assert ($version.Revision -eq 0 -and $identity.ProcessorArchitecture -ceq 'x64') 'Expected x64 package and Store-compatible fourth version component zero.'
if($DevelopmentIdentity){
    $name=if($ExperimentalUiAccess){'OpenDwell.Development.UIAccess.Unsigned'}else{'OpenDwell.Development.Unsigned'}
    Assert ($identity.Name -ceq $name -and $identity.Publisher -ceq 'CN=OpenDwell Development Placeholder') 'Development identities must be explicit, distinct placeholders.'
}else{
    Assert ($identity.Name -notmatch '(?i)(development|placeholder)' -and $identity.Publisher -notmatch '(?i)placeholder') 'A Partner Center candidate cannot use a placeholder identity.'
}
$application=$manifest.SelectSingleNode('/p:Package/p:Applications/p:Application',$manager)
Assert ($manifest.SelectNodes('/p:Package/p:Applications/p:Application',$manager).Count -eq 1) 'Expected one application entry.'
Assert ($application.Id -ceq 'OpenDwell' -and $application.Executable -ceq 'OpenDwell.exe' -and $application.EntryPoint -ceq 'Windows.FullTrustApplication') 'Unexpected application entry point.'
Assert ($application.GetAttribute('RuntimeBehavior',$manager.LookupNamespace('uap10')) -ceq 'packagedClassicApp' -and
    $application.GetAttribute('TrustLevel',$manager.LookupNamespace('uap10')) -ceq 'mediumIL') 'Expected packaged classic desktop application at medium integrity.'
$capabilities=@($manifest.SelectNodes('/p:Package/p:Capabilities/*',$manager) | ForEach-Object {$_.GetAttribute('Name')})
foreach($capability in $manifest.SelectNodes('/p:Package/p:Capabilities/*',$manager)){
    Assert ($capability.NamespaceURI -ceq $manager.LookupNamespace('rescap')) 'Expected restricted-capability declarations in the official namespace.'
}
$expectedCaps=if($ExperimentalUiAccess){@('runFullTrust','uiAccess')}else{@('runFullTrust')}
Assert (@(Compare-Object @($capabilities|Sort-Object) @($expectedCaps|Sort-Object)).Count -eq 0) 'Unexpected capabilities; elevation or other capabilities must not be added implicitly.'
$startupNodes=$manifest.SelectNodes('//desktop:StartupTask',$manager)
Assert ($startupNodes.Count -eq 1) 'Expected exactly one disabled startup task.'
$startup=$startupNodes[0]
Assert ($startup.TaskId -ceq 'OpenDwellStartup' -and $startup.Enabled -ceq 'false') 'Startup must remain disabled and user controlled.'
$extension=$startup.ParentNode
Assert ($application.SelectNodes('p:Extensions/*',$manager).Count -eq 1 -and
    $extension.Category -ceq 'windows.startupTask' -and $extension.Executable -ceq 'OpenDwell.exe' -and
    $extension.EntryPoint -ceq 'Windows.FullTrustApplication') 'The sole extension must launch the primary application directly as a startup task.'
$target=$manifest.SelectSingleNode('/p:Package/p:Dependencies/p:TargetDeviceFamily',$manager)
Assert ($target.Name -ceq 'Windows.Desktop' -and $target.MinVersion -ceq '10.0.19041.0') 'Unexpected desktop minimum target.'
$exe=Join-Path $unpacked 'OpenDwell.exe'
$bytes=[IO.File]::ReadAllBytes($exe);$text=[Text.Encoding]::UTF8.GetString($bytes)
$execution=[regex]::Matches($text,'<requestedExecutionLevel\b[^>]*>')
$expectedAccess=if($ExperimentalUiAccess){'true'}else{'false'}
Assert ($execution.Count -eq 1 -and $execution[0].Value -match '\blevel="asInvoker"' -and
    $execution[0].Value -match ('\buiAccess="'+$expectedAccess+'"')) 'Unexpected executable elevation/UIAccess manifest.'
$assembly=[Reflection.Assembly]::LoadFile($exe)
$runtime=$assembly.GetType('OpenDwellRuntime',$true)
Assert ([bool]$runtime.GetProperty('IsStoreBuild').GetValue($null) -and ![bool]$runtime.GetProperty('NativeCursorEnabled').GetValue($null)) 'Store runtime guards are not active.'
Assert ($startup.TaskId -ceq [string]$runtime.GetField('StartupTaskId').GetRawConstantValue()) 'Manifest startup-task identity must match the compiled runtime contract.'
Assert ((Get-AuthenticodeSignature -LiteralPath $exe).Status -eq 'NotSigned') 'Expected an unsigned preparation payload.'
Add-Type -AssemblyName System.Drawing
foreach($asset in @(
    @{Name='Square44x44Logo.png';Width=44;Height=44},@{Name='Square150x150Logo.png';Width=150;Height=150},
    @{Name='StoreLogo.png';Width=50;Height=50},@{Name='Wide310x150Logo.png';Width=310;Height=150}
)){
    $image=[Drawing.Image]::FromFile((Join-Path $unpacked ('Assets\'+$asset.Name)))
    try{Assert ($image.Width -eq $asset.Width -and $image.Height -eq $asset.Height -and $image.RawFormat.Guid -eq [Drawing.Imaging.ImageFormat]::Png.Guid) "Invalid PNG asset: $($asset.Name)"}finally{$image.Dispose()}
}
$info=Get-Content -LiteralPath (Join-Path $unpacked 'STORE-BUILDINFO.json') -Raw | ConvertFrom-Json
Assert ($info.ClickingStartsOff -eq $true -and $info.NativeCursorEnabled -eq $false -and $info.PackageInstalled -eq $false -and $info.StoreApproval -eq $false) 'Preparation metadata must not overstate runtime or approval status.'
Assert ($manifest.Package.Properties.DisplayName -ceq $info.AppDisplayName -and
    $startup.DisplayName -ceq $info.AppDisplayName) 'Application display name must match the recorded reservation input or development value.'
$inventory=@($info.PayloadFiles)
Assert ($inventory.Count -eq $expected.Count-1 -and @($inventory.File|Sort-Object -Unique).Count -eq $inventory.Count) 'Payload inventory must cover every content file except its own build-info document.'
foreach($record in $inventory){
    Assert ($record.File -ne 'STORE-BUILDINFO.json' -and $expected -contains $record.File) 'Unexpected payload inventory path.'
    $file=Get-Item -LiteralPath (Join-Path $unpacked $record.File)
    Assert ($file.Length -eq $record.Size -and (Get-FileHash -LiteralPath $file.FullName).Hash -ceq $record.SHA256) ('Payload inventory mismatch: '+$record.File)
}
$result=[ordered]@{Passed=$true;PayloadFilesVerified=$expected.Count;Identity=$identity.Name;Version=$identity.Version;
    Capabilities=$capabilities;StartupEnabled=$false;Registered=$false;Installed=$false;WackTested=$false}
[IO.File]::WriteAllText((Join-Path $work 'package-verification.json'),($result|ConvertTo-Json))
Write-Output ('PASS unsigned MSIX unpack/hash/manifest/PNG checks: '+$identity.Name+'; '+$expected.Count+' exact content files; no registration or launch.')
