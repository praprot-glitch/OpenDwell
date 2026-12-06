# Installation and uninstallation

## Current unsigned, non-UIAccess build

Build from the reviewed source, keep both executables and the included documentation in one permanent folder, and open `OpenDwell.exe`. The main app requests normal Windows administrator consent. If consent is declined, it will not start. An unsigned build may show publisher/reputation warnings; this document does not ask you to bypass a warning or weaken a security setting.

The optional `OpenDwell-Startup.exe` requests the same consent. The settings option **Start after Windows sign-in** adds the helper's path to the current user's `Software/Microsoft/Windows/CurrentVersion/Run/OpenDwell` value. Enable it only after choosing a permanent installation folder. OSK runs through Windows' normal launcher. No service, driver, updater, scheduled task or firewall rule is installed.

## Future signed UIAccess build

This edition is experimental until approved, signed and interactively tested. Windows requires a trusted Authenticode signature and an administrator-protected installation directory such as `%ProgramFiles%\Open Dwell`. Both executables must remain in the same folder. Installation/copying into that protected directory requires administrator approval; preserve its normal permissions. Do not add a root certificate, alter UAC policy, disable antivirus, or change folder access rules to force UIAccess to load.

Verify the approved publisher, timestamp and release hashes first. The protected folder must contain only the reviewed release files. The planned standard-user UIAccess edition is built with `-UiAccess -UiAccessAsInvoker`; both executables use `asInvoker` and the helper uses normal shell activation without forcing elevation. The separate elevated `-UiAccess` comparison build retains `requireAdministrator`. UIAccess is not a promise of access to UAC/logon desktops or every protected application.

Read [Microsoft's requirements](https://learn.microsoft.com/en-us/windows/win32/winauto/uiauto-securityoverview). The project's signed-release workflow is preparation only; no signed UIAccess release is currently provided.

## Operation

The main app opens OFF. Use the ON/OFF button to control dwell clicking. Turn other dwell-clicking applications OFF first. Settings, click modes and the OSK shortcut can be operated with the pointer. Position presets are in Settings → Position. Only top center and bottom center are horizontal; corners and side presets are vertical. Bottom presets sit above the taskbar. For dwell movement, select Drag, dwell on the dotted grip, move the pointer and dwell again to drop. The position is saved.

## Uninstall

1. If automatic sign-in launch was enabled, disable **Start after Windows sign-in** in Open Dwell Settings before removing or moving the app.
2. Select OFF, then Close and confirm Yes, exit. Allow its cursor-recovery child to finish. Do not remove the running recovery executable or overwrite an active installation.
3. Remove the installation folder after the processes exit. Removing a protected Program Files installation requires ordinary administrator approval.
4. Preferences are retained unless you choose to remove `%LocalAppData%\OpenDwell.settings` and `%LocalAppData%\OpenDwell.position`. See [privacy](../PRIVACY.md) for other optional logs/recovery files. Runtime recovery records should only be removed after the app and recovery process have exited and the normal cursor has been restored.

If the startup entry outlives a moved/deleted folder, remove only the `OpenDwell` value in the current user's Run key using Windows' normal management tools. Do not modify unrelated startup entries.
