# Open Dwell — unsigned Store preparation

This is a local Microsoft Store package candidate, not an approved or signed
Store release. Its identity may be an explicit development placeholder. It has
not been installed or registered by the preparation scripts. Do not expect this
unsigned artifact to replace your working desktop installation.

Open Dwell is a free, MIT-licensed mouse-only dwell clicker. Clicking starts OFF.
Use only one dwell-clicking engine at a time. The Store build declares `asInvoker`
without the desktop administrator startup helper. Actual installed-token behavior,
especially for the UIAccess experimental variant, is untested.

Store startup is opt-in through Windows Startup apps settings. The package's
`OpenDwellStartup` task is disabled by default. This build does not write the
desktop HKCU Run entry.

For conservative packaged behavior, global native-cursor replacement and the
cursor watchdog are disabled. The progress overlay can be hidden behind OSK or
other protected windows. This package has not established the desktop edition's
steady on-key OSK circle behavior. The optional UIAccess variant is experimental
and requires approval/signing/runtime checks. No Norton or universal game
compatibility is claimed.

Read `INSTALLATION.md`, `PRIVACY.md`, `SECURITY.md`, and `STORE-BUILDINFO.json`.
The build information identifies the variant, actual source snapshot, placeholder
or supplied identity, toolchain hashes and untested lifecycle/certification state.

Source: https://github.com/praprot-glitch/OpenDwell
Desktop installer: https://storybookforall.com/dwell-clicker
