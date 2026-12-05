# Privacy policy

This policy describes the Open Dwell runtime source provided for public review in [praprot-glitch/OpenDwell](https://github.com/praprot-glitch/OpenDwell). Maintainers must review this policy whenever data handling changes. It does not describe the separate behavior of Windows, an antivirus product, a download website, or a build/signing provider.

## Information used while running

Open Dwell runs locally. It observes mouse position and movement, mouse-button state, foreground windows, window bounds, and selected process identities to decide when and where to send a mouse action. Windows process/session information is used to recognize the on-screen keyboard, selected game compatibility paths, and its own cursor-recovery process. A per-user Windows identifier is used in local mutex names to prevent competing instances.

It uses Windows native APIs for simulated mouse input, transparent windows, cursor rendering, process information, and optional startup registration. It can launch, show, or minimize Windows On-Screen Keyboard when the user selects its OSK button. It does not record typed text, clipboard contents, audio, or video, or capture other applications' screen contents. Optional preview commands render Open Dwell's own windows to an image file at the path supplied by the caller. It does not send telemetry or perform network requests. There is no built-in updater or account system in the current runtime.

## Local files

`%LOCALAPPDATA%` and `%TEMP%` below mean the current Windows user's local application-data and temporary folders. They are descriptive locations, not public project links.

| Location | Purpose and contents |
| --- | --- |
| `%LOCALAPPDATA%/OpenDwell.settings` | Dwell timing, movement tolerance, click/display options, and selected circle color. |
| `%LOCALAPPDATA%/OpenDwell.position` | Toolbar location, orientation, and docking preference. |
| `%LOCALAPPDATA%/OpenDwell/CursorRing/Session-*/` | Local cursor ownership and recovery messages. These can contain a random token, process/session identifiers, process start time, and the executable's full path. The path may include a Windows username. |
| `%TEMP%/OpenDwell-cursor-*.ani` | Generated cursor animation images. The loader attempts to delete each temporary file after loading it. |
| `OpenDwell-error.txt` beside the executable | A local exception report if an unhandled error occurs. Stack traces may include file paths or other environment details. |

Cursor recovery uses a child process of the same application. It restores the existing cursor scheme after the parent exits unexpectedly; it does not save a new cursor scheme. Recovery messages are normally cleaned up, but interrupted cleanup or failed restoration can leave files behind.

## Microsoft Store preparation variant

The separate `STORE_BUILD` candidate uses the current package family's writable `%LOCALAPPDATA%/Packages/<package-family>/LocalState/OpenDwell/` directory for preferences, toolbar position, error reports, the optional diagnostics flag and diagnostics log. It does not automatically import or change settings from the administrator/portable edition. Updates normally retain package data; Windows app reset or uninstall removes this package-local data. The ordinary desktop installer's retained-preferences behavior does not describe the Store variant.

A loose Store preview uses `%LOCALAPPDATA%/OpenDwell/StorePreview/`. Validated preview-image commands instead isolate their temporary preference files in `PreviewData/` beside the requested image. Path inspection and automated pure tests do not create these directories.

The Store candidate does not change the system cursor or start a cursor-recovery child. Its existing click-through countdown overlay can be obscured by protected windows. The OSK shortcut launches the Windows keyboard normally; this does not imply permission to send input to it or to other protected/elevated windows.

The Store Settings button opens Windows' startup-app settings. A declared startup task is initially disabled, and the user controls it through Windows. This variant does not write the portable edition's `Run/OpenDwell` registry value. It adds no telemetry or network access.

## Optional diagnostics

In the desktop edition, diagnostics are off unless `OpenDwell-diagnostics.enabled` exists beside the executable when it starts. With that flag present, it can write `%TEMP%/OpenDwell-diagnostics.txt` during the first 30 minutes of the process. The Store variant uses the package-local flag and log locations described above.

The log contains timestamps, pointer coordinates relative to the toolbar, screen/window geometry, compatibility and click states, mouse-input flags, and names of Open Dwell's own controls. It does not intentionally include external window titles, external document contents, or typed text. Error files and cursor-recovery records can still reveal local paths. Review and redact files before sharing them. Logs are not uploaded automatically and are not automatically deleted by the diagnostic timer.

To stop diagnostic logging, remove the flag and restart Open Dwell. Old diagnostic/error files may be deleted after the application has closed. Close the application and its recovery process before manually removing remaining cursor-recovery files.

## Desktop startup, updates, and removal

The optional **Start after Windows sign-in** setting creates or removes the `OpenDwell` value in the current user's `Software/Microsoft/Windows/CurrentVersion/Run` registry key. It stores the startup launcher's path. The current launcher requests the normal Windows administrator approval; declining it prevents that launch.

Updates to this portable application require the user to replace its files. The runtime does not download replacements. Turn off automatic startup before moving or deleting the application folder. Close Open Dwell, remove its program folder, and optionally delete the local settings, position, and diagnostic files listed above. Turn startup off in Settings first so the registry entry is removed.

## External services and contact

Choosing to use a code host, build service, signing service, or issue tracker shares the submitted information with that provider under its own policy. A maintainer's explicit upload of source, build artifacts, or reports is separate from application runtime behavior.

Privacy contact: `OWNER_CONTACT` — **not assigned yet**. Replace this placeholder with a maintained contact before public release. Do not send personal logs to an unverified contact.
