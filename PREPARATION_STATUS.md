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

## Current provider status and remaining prerequisites

The initial Foundation application has been submitted and reviewed, without
approval. A follow-up eligibility inquiry is pending. Correspondence remains
private. Technical readiness does not establish the public adoption and
independent recognition needed for a future reapplication.

- Repository owner `praprot-glitch` has confirmed being the sole maintainer and release approver. Independent review is not claimed; private support/security contacts remain to be assigned.
- Initial source publication and the installer-source addition are complete. An unsigned Windows installer is available at https://storybookforall.com/dwell-clicker . This is not a signed release.
- Review asset/source ownership, license notices, signing policy, privacy policy, installation/removal instructions and application draft.
- Provide truthful maintenance/community/reputation evidence. A new project may not qualify for Foundation signing.
- Respond to the pending eligibility inquiry and reapply only with material new evidence or a provider-approved route. Approval and review time are not promised.

## After provider approval

- Configure the trusted GitHub build, manual signing policy, environment reviewers, exact expected signer and scoped API secret as described in `signpath/README.md`.
- Validate a real returned signature, timestamp and certificate chain. That positive signing path cannot be tested without provider access.
- Install the signed UIAccess candidate in an administrator-protected directory and test its launch, recovery-child handshake/cleanup, OSK and games before release.
- Have the user manually test protected-application compatibility. UIAccess and signing do not guarantee that another program accepts simulated input or stops scanning software.

Repository creation and source publication are separate from service approval. No signing service/account is configured, and no signed binary release is claimed here. Provider correspondence is tracked privately; see [Code signing policy](CODE_SIGNING.md) for the public signing status.

## Verified public source build

Source commit: `32268380cf006bc82b51e64dc2ed2707940211af`.
GitHub run: https://github.com/praprot-glitch/OpenDwell/actions/runs/47446715090 .
Both administrator and optional UIAccess jobs completed successfully. Artifacts remain unsigned review builds. SignPath signing has not run.

## First unsigned Windows installer

The installer and short click sound were added in source commit `aa071dce94a6505a970f5b0d29426d5a5f697c27`. Both Windows CI variants passed at https://github.com/praprot-glitch/OpenDwell/actions/runs/47452019873 . The distributed installer is compiled locally from the public revision identified by its `BUILDINFO.json`; it is not represented as a downloaded CI binary. Private tests, metadata checks and a workspace-only payload extraction fixture passed. The normal administrator installer, upgrade, shortcuts and uninstall have not been tested interactively on a disposable Windows machine. Existing PC dwell-clicker installations were preserved.
