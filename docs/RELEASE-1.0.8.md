# Open Dwell 1.0.8

- Position presets use a vertical toolbar at all four corners and at the middle left/right. Only top center and bottom center use a horizontal toolbar. Bottom presets use the monitor's working area, immediately above the taskbar.
- To move the toolbar freely with dwell: select Drag, hold still over the dotted grip until the countdown completes, move the pointer to the desired location, then hold still for one dwell to drop. The toolbar move uses an internal state and sends no mouse-button hold to another application. Physical dragging of the grip also remains available. The final position is saved.
- Old horizontal corner positions are converted to vertical when restored.
- Exit opens a confirmation with Cancel / Stay and Yes, exit. Both buttons support dwell even with power OFF. External application clicking is paused while this confirmation is open. Windows shutdown does not show the confirmation.
- The process requests shutdown level 0x100, the latest range reserved for applications, and promptly agrees to shutdown queries. It continues processing dwell while waiting for final shutdown. Windows controls termination and access to its shutdown screen; availability on “Shut down anyway” is not guaranteed. No actual PC shutdown was performed during automated validation.
- Setup offers Start Open Dwell now and Start Open Dwell after Windows sign-in. Startup launches this installation's launcher, and the application starts OFF. Deselecting startup removes only this installation's own existing startup entry.

The source includes a standard-user UIAccess build selected with `-UiAccess -UiAccessAsInvoker`. Its application and launcher use `asInvoker`; UIAccess requires a trusted signature and protected installation before it can be launched. The ordinary source installer remains unsigned and uses the administrator, non-UIAccess build. No publicly signed 1.0.8 installer is claimed by this source publication. Local test certificates, private keys and machine-specific trust installers are not included in the repository.

Created by Aleksander Praprotnik. Open Dwell remains free under the MIT licence.
