# Microsoft Store package preparation

This directory prepares unsigned MSIX review packages. It does not create a
Store account, reserve an identity, sign, register, install or submit a package.
No Microsoft Store certification or Windows App Certification Kit (WACK) pass is
claimed. The existing unsigned desktop installer is a separate artifact and is
not replaced by this preparation.

## Variants

| Variant | Executable manifest | Restricted package capabilities | Status |
| --- | --- | --- | --- |
| Baseline | `asInvoker`, `uiAccess=false` | `runFullTrust` | Conservative normal-user candidate; interactive packaged behavior untested |
| UIAccess experimental | `asInvoker`, `uiAccess=true` | `runFullTrust`, `uiAccess` | Requires approval and validation of Store/UIAccess signing and runtime behavior |

Neither variant declares `allowElevation`. Each declares `packagedClassicApp`,
`mediumIL` and an `asInvoker` executable for `OpenDwell.exe`; the actual UIAccess
process token and privileges remain untested. The desktop
`OpenDwell-Startup.exe` RunAs helper is excluded from the package. Startup is
declared as `desktop:StartupTask`, ID `OpenDwellStartup`, **Enabled=false**. The
Store build's Settings button opens Windows Startup apps settings for user control;
the Store runtime does not write the desktop app's HKCU Run entry.

The Store build disables global system-cursor replacement and its native cursor
watchdog. It retains a click-through progress overlay. Protected OSK windows can
cover that overlay; on-key OSK circle visibility is not proven in a package. This
restriction does not change the desktop installer's native OSK circle. Ordinary
apps, elevated apps, OSK, games, startup and package lifecycle require separate
interactive testing. No Norton compatibility or universal game support is promised.

## Build development packages

Use x64 Windows with .NET Framework 4.8, Git, and 64-bit PowerShell. From the
repository root:

```powershell
.\store\Build-StorePackage.ps1 `
  -OutputDirectory C:\Builds\OpenDwell-Store `
  -ToolchainDirectory C:\BuildTools\OpenDwell-Store

.\store\Build-StorePackage.ps1 `
  -OutputDirectory C:\Builds\OpenDwell-Store `
  -ToolchainDirectory C:\BuildTools\OpenDwell-Store `
  -ExperimentalUiAccess
```

Development identities are deliberately distinct:

- `OpenDwell.Development.Unsigned`
- `OpenDwell.Development.UIAccess.Unsigned`

Both use `CN=OpenDwell Development Placeholder`. These are not Store-reserved
identities and the unsigned packages are not installation-ready. The scripts do
not create self-signed certificates or modify machine certificate trust.

The tool bootstrap pins `Microsoft.Windows.SDK.BuildTools` **10.0.26100.9457**
and the official NuGet CLI **8.0.0**. It validates pinned file/package hashes,
the verifier's Microsoft Authenticode signature, NuGet package signatures, and
MakeAppx's Microsoft Authenticode signature before executing it. SDK files,
NuGet configuration, logs and caches stay in the selected toolchain directory.
No Windows SDK system installation is performed.

The build takes a source snapshot, records the base commit, working-tree dirty
state and every source hash, builds with `scripts/Build.ps1 -Store`, runs the
private/pure tests and `Verify-Release.ps1 -Store`, generates required PNG assets
from `assets/icon-preview.png`, and invokes MakeAppx with semantic validation
enabled. It never uses `/nv`. A second script unpacks the result and verifies
every packaged content hash, identity, version, capabilities, executable manifest,
Store runtime guards, startup declaration and image dimensions.
Each package build-info sidecar also records hashes and sizes for the executable,
documents, manifest and image assets. Its own JSON file and SDK footprint files
are explicitly excluded from that inventory to avoid a self-reference.

The package's fourth version component is always zero. The declared minimum
desktop target is `10.0.19041.0`; that declaration and `MaxVersionTested` are
candidate compatibility settings, not evidence that an installed package was
tested on that OS. Supply a reviewed `-MaxVersionTested` value when required.
Do not infer runtime compatibility from the SDK tool version.

## Partner Center identity candidate

The maintainer must first obtain the real reserved identity values from Partner
Center. This preparation does not create or inspect that account. A candidate
build explicitly requires all three values:

```powershell
.\store\Build-StorePackage.ps1 -Production `
  -PartnerCenterIdentityName '<exact Identity Name from Partner Center>' `
  -PublisherCN 'CN=<exact Publisher value from Partner Center>' `
  -PublisherDisplayName '<exact Publisher Display Name>' `
  -AppDisplayName '<exact reserved application display name>' `
  -OutputDirectory C:\Builds\OpenDwell-Store `
  -ToolchainDirectory C:\BuildTools\OpenDwell-Store
```

The script rejects omitted values, recognized placeholders and a dirty source
tree. It cannot verify that user-supplied values are reserved in Partner Center.
`-AppDisplayName` defaults to `Open Dwell`; that default is suitable for a real
candidate only if that exact display name has been reserved for this account.
Otherwise supply the actual reserved application name explicitly. No name
reservation has been performed by this preparation.
The result remains unsigned, uninstalled and unapproved. Experimental UIAccess
must be selected separately and justified during restricted-capability review.
Different capability variants with the same production identity/version cannot
be treated as separate side-by-side apps; choose and review the intended variant.

Before submission, complete account/identity checks, policy and restricted
capability review, supported installed-runtime testing, startup/uninstall/data
lifecycle tests, accessibility testing, WACK and the Store's current validation.
Plain `.msix` preparation is not a `.msixupload` submission package. Signing and
submission choices must follow the actual Partner Center workflow and approval.

## Official references

- [MakeAppx packaging and unpacking](https://learn.microsoft.com/en-us/windows/msix/package/create-app-package-with-makeappx-tool)
- [NuGet package signature verification](https://learn.microsoft.com/en-us/nuget/reference/cli-reference/cli-ref-verify)
- [Packaged application manifest](https://learn.microsoft.com/en-us/uwp/schemas/appxpackage/uapmanifestschema/element-application)
- [Application capabilities](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/app-capability-declarations)
- [Startup task declaration](https://learn.microsoft.com/en-us/uwp/schemas/appxpackage/uapmanifestschema/element-desktop-startuptask)
