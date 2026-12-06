# Open Dwell

Open Dwell is a free, independent mouse-only accessibility application for 64-bit Windows, created by **Aleksander Praprotnik**. Hold the pointer still to click. The compact always-on-top toolbar offers Left, Right, Double, Drag, an on-screen keyboard shortcut, settings, and ON/OFF. No keyboard shortcut is required to operate it.

**Signing status: preparation only. SignPath Foundation has not approved this project, and this source package contains no signed release.**

![Open Dwell icon](assets/icon-preview.png)

## Features

- Adjustable dwell time in seconds and movement tolerance.
- One click per target until pointer movement, with optional repeating.
- One-use click modes or locked Right, Double and Drag modes; Left unlocks.
- Five progress-circle colors and a short click sound with an ON/OFF setting.
- Windows OSK shortcut and native progress animation over eligible OSK keys.
- Remembered toolbar position; only top center and bottom center are horizontal, with bottom presets above the taskbar.
- Move the toolbar by selecting Drag, dwelling on its dotted grip, moving the pointer and dwelling again to drop.
- Dark/White appearance in Settings and a mouse-operated exit confirmation.
- Cursor recovery after normal exit or a detected parent-process failure.

Compatibility varies. Some games and protected applications reject simulated input or hide desktop overlays. Administrator permission or signing does not guarantee control of every application. The optional UIAccess build needs a trusted signature and protected installation; its OSK/game compatibility remains to be tested after signing. This project is not affiliated with Smartbox or Norton.

## Download and installation

The public repository is [praprot-glitch/OpenDwell](https://github.com/praprot-glitch/OpenDwell), owned by the GitHub account [@praprot-glitch](https://github.com/praprot-glitch). Its default branch is `main`. The source is provided here for public review.

Download the **unsigned Windows installer** from [Open Dwell on Storybook for All](https://storybookforall.com/dwell-clicker). The page provides its SHA-256 checksum. The installed `BUILDINFO.json` identifies the exact public source commit and payload hashes. A signed release is not available yet.

Source version **1.0.8** and its [release notes](docs/RELEASE-1.0.8.md) are included here. Website downloads are separate artifacts; check their displayed version and build information.

Read [installation and uninstallation](docs/INSTALLATION.md). Use one dwell-clicking application at a time. Open Dwell starts with clicking OFF.

## Build from source

Use 64-bit Windows with .NET Framework 4.8 and PowerShell 7 or Windows PowerShell 5.1. No NuGet packages or downloaded compiler are required. The compiler and references come from Windows' installed .NET Framework.

```powershell
./scripts/Build.ps1 -OutputDirectory dist
./scripts/Verify-Release.ps1 -Path dist
./scripts/Test.ps1 -BuildDirectory dist
```

The build produces two unsigned AMD64 executables with matching `Open Dwell` product metadata and a version from [VERSION](VERSION). It does not install or run the application. The legacy framework compiler may embed differing PE timestamps; this is a source-controlled build with verifiable CI origin, not a byte-for-byte reproducibility claim.

For an approved signing workflow, `Build.ps1 -UiAccess -UiAccessAsInvoker` builds the standard-user UIAccess edition. Verify it with `Verify-Release.ps1 -RequireUIAccess -ExpectUnelevatedUiAccess` and test with `Test.ps1 -ExpectUnelevatedUiAccess`. Do not launch an unsigned UIAccess build. Both executables use `asInvoker`; the helper keeps UIAccess disabled and uses normal shell activation. The separate `-UiAccess` build without `-UiAccessAsInvoker` retains the administrator launch policy for comparison.

Automated tests use fake input senders and private cursor resources. They do not operate desktop apps, inject live clicks, or validate protected-app compatibility. Interactive tests are documented in the [release checklist](docs/RELEASE_CHECKLIST.md).

The offline Windows installer sources are in [installer](installer/README.md). Building it additionally requires a verified Inno Setup 7 compiler. Setup installs under Program Files, creates shortcuts and a normal Windows uninstaller, retains saved preferences, and offers startup at Windows sign-in and immediate launch.

## Microsoft Store preparation

A separate MSIX candidate is being prepared in [store](store/README.md). Its standard-user build preserves the mouse-operated toolbar, click modes, sound and saved position while using package-local data and Windows-managed startup. It is not a Store-approved or signed release. The existing administrator installer remains the published desktop edition.

The Store candidate uses a click-through progress overlay. Its native OSK cursor animation and recovery child remain disabled until packaged cursor ownership and crash recovery are validated. Protected/elevated windows, OSK typing and game compatibility require separate installed-package tests; Microsoft Store package signing alone does not establish those features. See [Store preparation and remaining checks](docs/MICROSOFT_STORE.md).

## Code signing policy

See [CODE_SIGNING.md](CODE_SIGNING.md) for the draft policy, signing status, maintainer roles, required approvals, and conditional attribution. See [SignPath setup](docs/signpath-quickstart.md) and the [application draft](docs/application.md) for the remaining human/account steps. Each signing request and published release must be reviewed by the assigned maintainer. The prepared workflow never publishes a GitHub Release automatically.

## Privacy and support

Open Dwell stores preferences and recovery data locally; optional diagnostic logs can contain pointer and process metadata. Read [PRIVACY.md](PRIVACY.md) before sharing logs. The application has no built-in telemetry, network update check or account system. GitHub/SignPath services have their own policies when used by maintainers or visitors.

Use the [repository issue tracker](https://github.com/praprot-glitch/OpenDwell/issues) for ordinary bugs and follow [SECURITY.md](SECURITY.md) for sensitive reports. A private security contact remains unassigned. Do not include passwords, certificate private keys, or personal screenshots in issues.

## License and origin

The application, launcher, build scripts and project-created icon are provided under [MIT](LICENSE.txt). The icon generator is in [tools/CreateOpenDwellIcon.cs](tools/CreateOpenDwellIcon.cs). Runtime dependencies are Windows and Microsoft .NET Framework system libraries. No Smartbox binaries, signing identities or proprietary source are included. See [contribution guidance](CONTRIBUTING.md).
