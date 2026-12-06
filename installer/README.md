# Open Dwell Windows installer sources

These files create an offline installer for the current administrator,
non-UIAccess source build. They do not install Open Dwell on the build computer,
uninstall Smartbox Dwell Clicker 2, or publish/upload an artifact.

The installer installs the two app executables and their documentation under
Program Files, creates Start menu/optional desktop shortcuts, and registers a
normal Windows uninstaller. Settings and toolbar position are preserved.
Setup offers sign-in startup and immediate launch. Clear either option if unwanted.
The installer and application are unsigned; there is no Norton compatibility claim.

## Build

Requirements: x64 Windows, Git, PowerShell 7 or 64-bit Windows PowerShell, .NET
Framework 4.8, and an independently verified Inno Setup 7 compiler. The compiler
is a build dependency; it is not included in the public installer source package.

```powershell
.\Build-Installer.ps1 `
  -RepositoryRoot C:\Source\OpenDwell `
  -InnoSetupCompiler 'C:\Tools\InnoSetup7\ISCC.exe' `
  -OutputDirectory C:\Builds\OpenDwell-Installer
```

For a release, additionally pass `-ExpectedCommit` with the reviewed 40-digit Git
commit ID. The build rejects tracked uncommitted changes, archives the selected
Git commit to a separate work directory, builds from that archive with the
project's existing scripts, and runs its private/pure tests and release verifier.
It does not launch the GUI, send live mouse input, or change the checkout.

The Inno compiler must have a valid signature from its official publisher
`Pyrsys B.V.`. This identity was checked against the official current download
page. Review that check if upstream changes publisher in a future release.

Outputs include the installer, `BUILDINFO.json`, checksums, installation guide,
and a source-only ZIP containing these installer/build files. The build-info
manifest states the actual local build origin, source revision/tree/archive hash,
installer-source hashes, compiler hash, and payload hashes. It does not claim a
reproducible binary build or GitHub Actions binary origin.

## Review and testing

The build also compiles a separate workspace-only Inno fixture with a different
AppID, lowest privileges, no uninstaller/Apps registration, no shortcuts, no
post-install launch, no startup cleanup and no Restart Manager activity. It
silently extracts the same payload/file mappings into a new workspace folder
and verifies every file's hash, plus unchanged preferences/startup entries.
That fixture is never included in the release output.

Compilation, payload extraction and metadata/private-test verification do not
prove an interactive install, upgrade, launch, or uninstall. Test those separately in a disposable
Windows environment before a general release. Confirm Program Files destination,
shortcuts, optional launch, .NET prerequisite handling, normal uninstall, and
preservation of user preferences and unrelated startup entries.

The uninstaller has no recursive delete directives. Its only custom registry
cleanup removes the current user's `Run\OpenDwell` value when it exactly matches
this installation's startup helper command. It does not touch other app entries.

## Official Inno Setup references

- [Downloads](https://jrsoftware.org/inno-setup/downloads)
- [Portable compiler installation](https://jrsoftware.org/inno-setup/documentation/topic_technotes.htm)
- [CloseApplicationsFilter](https://jrsoftware.org/inno-setup/documentation/topic_setup_closeapplicationsfilter.htm)
- [Architecture restrictions](https://jrsoftware.org/inno-setup/documentation/topic_setup_architecturesallowed.htm)

The project is MIT licensed; the application's `LICENSE.txt` is included in the
installer. Inno Setup's separate license applies to its compiler and runtime.
