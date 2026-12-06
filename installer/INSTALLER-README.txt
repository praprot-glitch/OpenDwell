Open Dwell for Windows - installer edition

Requirements
Windows 10 or Windows 11 on x64 (Intel/AMD), with .NET Framework 4.8.
This installer does not download prerequisites. ARM64 has not been validated
and is excluded by this installer.

Install
Open OpenDwell-Setup-<version>.exe and review the installer information.
Installation requires ordinary Windows administrator consent. The default
location is Program Files\Open Dwell. A Start menu entry is created; a desktop
shortcut can be selected. Setup offers immediate launch and startup after Windows
sign-in; review and clear either option if unwanted.

This release and installer are unsigned. Windows and antivirus programs may
display publisher or reputation warnings. A trusted signature/UIAccess release
is not included, and Norton compatibility is not promised.

Use
Start Open Dwell from its shortcut and approve normal administrator consent.
The app opens with clicking OFF. Turn it ON when ready. Keep other dwell-clicking
apps OFF while using Open Dwell. Close a previous portable Open Dwell copy before
launching this installed copy, because the app allows only one active instance.

Saved preferences and toolbar position remain in the current user's LocalAppData
OpenDwell.settings and OpenDwell.position files. The installer does not reset them.
Start after Windows sign-in is optional in Setup and inside Settings.
If an older copy already had automatic startup enabled, turn that option OFF in
the older copy before enabling it in the installed copy.

Upgrade
The normal Windows installer can ask to close files from this Open Dwell
installation that are in use. It does not kill unrelated programs. A portable
copy running from another folder must be closed manually before launching the
installed version. Keep any unsaved work in other programs safe as usual.

Uninstall
Turn Open Dwell OFF, close it, and let its cursor-recovery child finish first.
Use Windows Settings > Apps > Installed apps > Open Dwell > Uninstall, or the
Start menu Uninstall Open Dwell entry. The uninstaller removes its tracked
installed files and shortcuts. It preserves preferences, position, unrelated
files and other programs. It removes the current user's optional Run\OpenDwell
entry only when the value points exactly to this installation's startup helper.
Other users should disable their own automatic startup before removal.

This package does not remove or alter Smartbox Dwell Clicker 2. Choosing a
default accessibility tool or replacing a shortcut elsewhere is a separate step.

Source and build information
https://github.com/praprot-glitch/OpenDwell
BUILDINFO.json records the exact source revision and hashes of the built payload.
The source build is compiled locally from that public Git commit; it is not
represented as a downloaded GitHub Actions artifact or a signed release.

The separate INSTALLATION.md describes the project's portable and future signed
UIAccess editions. This document covers this standard installer edition.

