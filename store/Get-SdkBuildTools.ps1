[CmdletBinding()]
param([Parameter(Mandatory)][string] $ToolchainDirectory)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
if($env:OS -ne 'Windows_NT'){throw 'The Microsoft packaging tools require Windows.'}
$root=[IO.Path]::GetFullPath($ToolchainDirectory)
New-Item -ItemType Directory -Path $root -Force | Out-Null
$sdkVersion='10.0.26100.9457'
$nugetVersion='8.0.0'
$nugetHash='D4DDB222CB8FCA8200B59E82286C0CBA9C29B4FCE6F9835FDFA54E67C9483D07'
# Full package SHA512 from the official NuGet catalog, verified 2026-12-05.
$sdkHash='bVwznDT8AETSle4ePhMLXMFrjvLjHje6AoHzX0cZgJ7nhBfixZID1t5GJvpiNANNbndO58BbLv9VfMHUbQ9mTA=='
$nuget=Join-Path $root ('nuget-'+$nugetVersion+'.exe')
$name='microsoft.windows.sdk.buildtools.'+$sdkVersion+'.nupkg'
$package=Join-Path $root $name
if(!(Test-Path -LiteralPath $nuget)){
    Invoke-WebRequest -Uri ('https://dist.nuget.org/win-x86-commandline/v'+$nugetVersion+'/nuget.exe') -OutFile $nuget
}
if((Get-FileHash -LiteralPath $nuget -Algorithm SHA256).Hash -cne $nugetHash){throw 'Pinned NuGet verifier hash mismatch.'}
function Assert-MicrosoftSignature([string] $Path){
    $signature=Get-AuthenticodeSignature -LiteralPath $Path
    if($signature.Status -ne 'Valid' -or $null -eq $signature.SignerCertificate -or
        $signature.SignerCertificate.Subject -notmatch '(^|,\s*)O=Microsoft Corporation(,|$)'){
        throw "Expected a valid Microsoft Authenticode signature: $Path"
    }
    return $signature
}
$nugetSignature=Assert-MicrosoftSignature $nuget
if(!(Test-Path -LiteralPath $package)){
    Invoke-WebRequest -Uri ('https://api.nuget.org/v3-flatcontainer/microsoft.windows.sdk.buildtools/'+$sdkVersion+'/'+$name) -OutFile $package
}
$hash=[Security.Cryptography.SHA512]::Create();$stream=[IO.File]::OpenRead($package)
try{$actual=[Convert]::ToBase64String($hash.ComputeHash($stream))}finally{$stream.Dispose();$hash.Dispose()}
if($actual -cne $sdkHash){throw 'Pinned Microsoft SDK package SHA512 mismatch.'}
$config=Join-Path $root 'NuGet.Config'
[IO.File]::WriteAllText($config,'<configuration><packageSources><clear /></packageSources></configuration>')
$cacheVariables=@('NUGET_PACKAGES','NUGET_HTTP_CACHE_PATH','NUGET_PLUGINS_CACHE_PATH','NUGET_SCRATCH')
$savedEnvironment=@{}
foreach($name in $cacheVariables){$savedEnvironment[$name]=[Environment]::GetEnvironmentVariable($name,'Process')}
try{
    foreach($name in $cacheVariables){[Environment]::SetEnvironmentVariable($name,(Join-Path $root ('cache\'+$name)),'Process')}
    $verification=@(& $nuget verify -All $package -ConfigFile $config -Verbosity detailed -NonInteractive -ForceEnglishOutput 2>&1)
    $exitCode=$LASTEXITCODE
    [IO.File]::WriteAllLines((Join-Path $root 'sdk-package-verification.log'),[string[]]$verification)
    if($exitCode -ne 0){throw 'Microsoft SDK NuGet package signature verification failed. See the toolchain log.'}
}finally{
    foreach($name in $cacheVariables){[Environment]::SetEnvironmentVariable($name,$savedEnvironment[$name],'Process')}
}
# Extract into a fresh directory, so an old or replaced side-by-side DLL cannot
# be reused merely because the executable still has a valid signature.
$extraction=Join-Path $root ('extracted\'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $extraction -Force | Out-Null
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive=[IO.Compression.ZipFile]::OpenRead($package)
try{
    foreach($entry in $archive.Entries){
        $destination=[IO.Path]::GetFullPath((Join-Path $extraction $entry.FullName))
        if(!$destination.StartsWith($extraction+'\',[StringComparison]::OrdinalIgnoreCase)){
            throw 'The SDK package contains an invalid extraction path.'
        }
    }
}finally{$archive.Dispose()}
[IO.Compression.ZipFile]::ExtractToDirectory($package,$extraction)
$candidates=@(Get-ChildItem -LiteralPath $extraction -Recurse -Filter MakeAppx.exe -File |
    Where-Object {$_.Directory.Name -ceq 'x64'})
if($candidates.Count -ne 1){throw 'Expected exactly one x64 MakeAppx tool in the verified SDK package.'}
$makeappx=$candidates[0]
$toolSignature=Assert-MicrosoftSignature $makeappx.FullName
$result=[ordered]@{
    SdkPackage='Microsoft.Windows.SDK.BuildTools';SdkVersion=$sdkVersion
    PackageSHA512=$sdkHash;PackageSHA256=(Get-FileHash -LiteralPath $package).Hash
    NuGetVersion=$nugetVersion;NuGetSHA256=$nugetHash
    NuGetSigner=$nugetSignature.SignerCertificate.Subject;PackageSignatureVerification='NuGet verify -All passed'
    MakeAppxPath=$makeappx.FullName;MakeAppxSHA256=(Get-FileHash -LiteralPath $makeappx.FullName).Hash
    MakeAppxSigner=$toolSignature.SignerCertificate.Subject
}
[IO.File]::WriteAllText((Join-Path $root 'toolchain-manifest.json'),($result|ConvertTo-Json))
[pscustomobject]$result
