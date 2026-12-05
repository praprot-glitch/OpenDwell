# Store candidate installation status

No installable signed Store release is provided by this package preparation.
The unsigned development MSIX is for schema, payload and source review. The
scripts do not install/register it, create a certificate, add certificate trust,
change UAC, or configure a Store account.

A future approved Store release should be acquired and managed through the
normal Microsoft Store/Windows package workflow. It will need the actual Partner
Center identity and all applicable policy, capability, signing and runtime checks.
The experimental UIAccess variant has additional unresolved review/test gates.

The baseline manifest launches `OpenDwell.exe` directly at normal user integrity.
It does not include the administrator RunAs helper or request `allowElevation`.
That limits access to higher-privilege applications; successful desktop installer
tests cannot be counted as successful packaged-runtime tests.

The `OpenDwellStartup` startup task is declared disabled. The Store build's
startup control opens Windows Startup apps settings, where users choose whether
startup is enabled. No startup change is made by this package build or its tests.

The Store runtime keeps global cursor mutation/watchdog behavior disabled and
uses the overlay display. Protected OSK windows may cover it. Validate display,
input, ON/OFF, settings, OSK, ordinary/elevated apps and any intended games only
after a legitimately signed candidate can be installed in an appropriate test
environment. Current automated checks do not prove these interactive behaviors.

Uninstallation and data retention must be validated for the future actual package
identity. Windows package data redirection/removal differs from the portable
desktop edition; do not assume the desktop settings-retention behavior is the
same. Stop clicking and close the app before any package removal. The desktop
installer and its saved preferences remain unchanged by this preparation.
