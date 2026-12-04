# Preparation status

Prepared for initial source publication at https://github.com/praprot-glitch/OpenDwell. The public repository has been created and its owner approved publication on 2026-12-05. This is a source-project package, not a SignPath approval or signed release.

## Checked locally

- Built administrator and optional UIAccess variants from the included source using the supplied PowerShell build script.
- Verified matching `Open Dwell` product metadata, version `1.0.0.0`, AMD64 PE format and the intended main/helper manifests.
- Passed command-line validation, game-pointer normalization, relative-motion, private native-cursor/animation and fake mouse-pulse tests in both variants.
- Confirmed the signed-release verification gate rejects unsigned executables and the manifest gate rejects the wrong UIAccess edition.
- Parsed all PowerShell scripts, workflow YAML, inline workflow PowerShell and artifact XML. Workflow actions are pinned to commits resolved from their official repositories.
- Reviewed source dependencies and scanned the source package for this development machine's private paths and runtime artifacts.
- Preserved the separately installed/working Open Dwell executable. This project has not replaced or restarted it.

The test script loads assemblies and private cursor resources without launching the GUI or injecting real input. These checks do not prove interactive compatibility. Local builds use the installed framework compiler; differing PE timestamps are expected.

## Still required before an application/publication

- Repository owner: the GitHub account `praprot-glitch`. Assign a consenting reviewer, release approver, and private support/security contacts; complete the remaining identity/evidence fields.
- The approved initial source publication is complete: 31 project files on `main`. Establish a real public binary release/download page before claiming a released signed application.
- Review asset/source ownership, license notices, signing policy, privacy policy, installation/removal instructions and application draft.
- Provide truthful maintenance/community/reputation evidence. A new project may not qualify for Foundation signing.
- The owner submits the actual application and responds to the Foundation's review. Approval and review time are not promised.

## After provider approval

- Configure the trusted GitHub build, manual signing policy, environment reviewers, exact expected signer and scoped API secret as described in `signpath/README.md`.
- Validate a real returned signature, timestamp and certificate chain. That positive signing path cannot be tested without provider access.
- Install the signed UIAccess candidate in an administrator-protected directory and test its launch, recovery-child handshake/cleanup, OSK and games before release.
- Have the user manually test protected-application compatibility. UIAccess and signing do not guarantee that another program accepts simulated input or stops scanning software.

Repository creation and initial source publication are separate from service approval. No SignPath application has been submitted, no signing service/account has been configured, and no signed binary release is claimed here.

## Verified public source build

Source commit: `32268380cf006bc82b51e64dc2ed2707940211af`.
GitHub run: https://github.com/praprot-glitch/OpenDwell/actions/runs/47446715090 .
Both administrator and optional UIAccess jobs completed successfully. Artifacts remain unsigned review builds. SignPath signing has not run, and its application remains unsubmitted.
