# Release checklist

This is the project's proposed manual release procedure. It is not evidence that a workflow, signing account, or release has been approved or run. Production signing remains unavailable until the provider and project owner complete the setup described in [CODE_SIGNING.md](../CODE_SIGNING.md).

## Review the candidate

- [ ] Record the version, source commit, intended tag, and named reviewer/approver.
- [ ] Review source, dependencies, build scripts, workflows, and manifest changes.
- [ ] Verify product/version metadata and all license notices.
- [ ] Review startup, input, cursor cleanup, permissions, and privacy changes.
- [ ] Confirm the public feature description and known limitations match this candidate.

## Build and validate

- [ ] Build through the declared process from the reviewed commit.
- [ ] Record the CI run or equivalent build evidence and toolchain information.
- [ ] Run the provided checks and relevant manual accessibility checks; record failures and untested behavior.
- [ ] Confirm the expected artifact inventory and record unsigned SHA-256 hashes.
- [ ] Exclude local settings, logs, personal screenshots, credentials, and machine-specific helper files.

## Sign, only after the provider enables the project

- [ ] Confirm the signing service uses the agreed repository, trusted build, source-origin check, and artifact rules.
- [ ] Confirm the request matches the reviewed commit, build, version, and files.
- [ ] Have the assigned approver manually approve or reject this request.
- [ ] Retrieve the returned artifact and verify its Authenticode signature, certificate chain, timestamp, and expected publisher.
- [ ] Record the signed hashes and link the signing/build records to the release.
- [ ] Stop if signatures, provenance, metadata, or validation do not match expectations.

## Publish and maintain

- [ ] Obtain the owner's authorization for the concrete public release.
- [ ] Publish the verified artifacts, source reference, hashes, release notes, privacy/removal instructions, and Code signing policy link.
- [ ] Add SignPath attribution only if signing has actually been approved and provided.
- [ ] Keep review and build records and provide the assigned contact for reports.

Unsigned local or CI builds must be labeled unsigned. A source tag or green build status alone must never be labeled a signed release.
