# Microsoft Store preparation

Open Dwell's WinForms desktop architecture can be packaged as an x64, full-trust MSIX application. The prepared Store candidate is a feasibility build, not a certified Store release. The existing downloadable administrator installer is separate.

## Prepared variants

| Variant | Main executable | Package permissions | Intended check |
| --- | --- | --- | --- |
| Baseline | `asInvoker`, `uiAccess=false` | `runFullTrust` | Normal desktop clicking, package construction and ordinary launch. |
| Experimental accessibility candidate | `asInvoker`, `uiAccess=true` | `runFullTrust`, `uiAccess` | Microsoft restricted-capability review and a real signed/installed UIAccess test. |

Neither variant requests `allowElevation`. The baseline cannot send input to higher-integrity windows. The experimental candidate's extra manifest flag is not an entitlement to launch unsigned or to control Norton. Restricted capabilities require Store approval. [Capability declarations](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/app-capability-declarations), [UIAccess requirements](https://learn.microsoft.com/en-us/windows/win32/winauto/uiauto-securityoverview).

## Runtime changes

- Both Store variants launch the main app directly as a standard desktop process. The portable startup helper is not the package entry point.
- All nine toolbar controls, default OFF, selected-mode indication, locks, click sound and remembered position stay in the application.
- Preferences and diagnostics use package-local writable storage. There is no automatic migration from the current desktop copy. See [privacy](../PRIVACY.md).
- Windows controls the declared, initially disabled sign-in startup task. The settings button opens Windows startup-app settings instead of registering an absolute versioned executable path.
- The per-user singleton remains shared with the desktop edition. An inaccessible existing instance fails closed; two click engines must not run together.
- The Store candidate uses the existing click-through progress overlay. It does not change the system cursor or start its recovery child. Native OSK cursor animation stays disabled because package data redirection could split cursor-ownership records between editions. It needs a proven shared lease and packaged crash-recovery test before enabling it.

## What the local checks establish

The preparation scripts build unsigned payloads, run private/pure mouse and cursor-resource tests, inspect the embedded execution manifests and metadata, validate the MSIX with the official Windows SDK packager, unpack it, and compare the payload hashes and image assets. These checks do not install the package, alter certificate trust, or prove Store acceptance.

Microsoft signs approved MSIX packages through Store distribution. That does not automatically sign the current standalone EXE installer or prove this application's executable-level UIAccess behavior. An open Microsoft issue reports packaged UIAccess problems; it is a reason for testing, not proof that this WinForms candidate cannot work. [Signing options](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/code-signing-options), [reported issue](https://github.com/microsoft/WindowsAppSDK/issues/1669).

## Required before a Store upload

1. Register the owner's Microsoft Store developer account and reserve the product name. The owner handles identity verification, sign-in and MFA.
2. Copy the exact package identity name, publisher CN and publisher display name from Partner Center's Product identity page into the production package build. Development placeholder identities must not be submitted. [Product identity](https://learn.microsoft.com/en-us/windows/apps/publish/view-app-identity-details).
3. Choose the baseline or accessibility candidate. Use a new four-part package version ending in zero for an update; do not reuse an already distributed identity/version for different content.
4. Review the [listing draft](STORE_LISTING.md), privacy/support links, package permissions and [capability justification](STORE_CAPABILITY_JUSTIFICATION.md). Do not publish unsupported compatibility claims.
5. Test a legitimately signed and installed package in a disposable Windows environment, then run Windows App Certification Kit and Partner Center validation. No WACK or installed-runtime pass is implied by a successful package build.

## Installed-package test checklist

- Startup OFF; all nine controls are mouse reachable; one click per dwell; pointer movement rearms; selected mode and locked modes remain visible; OFF/Close release held buttons.
- Left, Right, Double and Drag on harmless ordinary desktop controls. Test games individually.
- Toolbar docking/orientation, multiple monitors and high DPI; preferences and position persist after reopening and updating.
- Package reset/uninstall handles Store data as documented and preserves the separate desktop edition.
- Startup is disabled by default; enabling/disabling it in Windows actually works and starts the app OFF.
- A running desktop/elevated instance prevents a second Store GUI, and vice versa, without changing mutex permissions.
- OSK launch, overlay visibility and actual key input are separate tests. Do not equate opening the keyboard with successful typing.
- For an approved UIAccess variant, verify actual launch, privilege, input acceptance and process cleanup before any protected-app compatibility claim. Norton testing is user operated.

The current preparation does not establish universal game support, Norton control, or an antivirus scanning exemption.
