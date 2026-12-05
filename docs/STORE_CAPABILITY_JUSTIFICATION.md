# Store capability justification draft

For owner review against the final package manifests and actual test results. These notes do not establish Microsoft approval, Store publication or successful packaged-runtime tests. Use only the sections matching the chosen submission.

## runFullTrust — desktop candidate

Open Dwell is a Windows Forms accessibility application for people who can move a pointer but find repeated physical mouse-button presses difficult. A stationary pointer triggers the selected mouse action after an adjustable dwell. Its mouse-operated toolbar offers ON/OFF, Left, Right, Double, Drag, Release, OSK and Settings.

The app needs full-trust desktop execution to use Windows pointer-position and simulated-mouse APIs, manage its accessibility toolbar and countdown overlay, and open the existing Windows On-Screen Keyboard. The Store build requests an `asInvoker` executable and the `packagedClassicApp`/`mediumIL` process model, without `allowElevation`. Clicking starts OFF; the user chooses when to enable it and which action to select. There is no remote-control or network service.

The Store candidate does not change the global system cursor or start a cursor-recovery child. Its private settings and diagnostics use package-local writable storage. A declared startup task is initially disabled and is controlled through Windows Startup apps settings. The portable app's Run registry entry and administrator startup helper are not used.

Before submission, attach installed-package results for startup OFF, ordinary desktop clicking, all mouse-operated controls, data persistence/lifecycle, Windows startup integration and single-instance coexistence. Opening OSK is separate from permission to send input to its keys; do not claim that typing works until tested.

## uiAccess — experimental accessibility candidate only

Use only when the executable actually requests UIAccess and the package includes the correctly cased `uiAccess` restricted capability. The local unsigned preparation cannot establish a successful UIAccess launch.

The target scenario is alternative mouse input for people who have difficulty physically clicking. UIAccess is requested so user-controlled dwell input and its necessary toolbar/countdown feedback can operate across supported desktop privilege boundaries, including supported interaction with Windows On-Screen Keyboard.

The application does not claim support for logon/UAC secure desktops, every protected app or game, or an antivirus scanning exemption. Native system-cursor replacement remains disabled in this Store preparation variant. Add the actual signed package's launch, process-privilege and input results here before submission. Norton compatibility must remain unproven unless the owner has manually verified it.

## Elevation

Neither prepared Store variant declares `allowElevation`. Do not request it simply because the separate desktop installer uses an administrator manifest. Any future elevation request needs a specific feature justification and Microsoft's separate approval.

## Reviewer test outline

1. Close other dwell-clicking programs. Launch Open Dwell and confirm it starts OFF.
2. Select Left, turn ON, and dwell over a harmless ordinary desktop test button. Move the pointer to rearm the next click.
3. Select Right once and verify one-use return to Left. Select a mode twice to lock it, then choose Left to unlock.
4. Test Double and Drag, including release on OFF/Close.
5. Test the overlay and all nine toolbar controls at supported DPI and monitor arrangements.
6. Test OSK launch, overlay visibility and actual key input separately. Record blocked targets accurately.
7. Test startup opt-in, reopening/update persistence, reset and uninstall with the final package identity.

Source references: [capability approval process](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/app-capability-declarations), [UIAccess requirements](https://learn.microsoft.com/en-us/windows/win32/winauto/uiauto-securityoverview), [submission options](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/manage-submission-options).
