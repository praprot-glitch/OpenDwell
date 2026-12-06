# Prepare a SignPath Foundation application

This checklist is for the project owner. The public repository [praprot-glitch/OpenDwell](https://github.com/praprot-glitch/OpenDwell) is owned by [@praprot-glitch](https://github.com/praprot-glitch), with source provided for public review. This package does not configure a SignPath signing account or establish provider approval. Keep application correspondence private.

The initial application has already been submitted and reviewed, without
Foundation approval. A follow-up eligibility inquiry is pending. Reapplication
should describe material new public adoption or independent recognition;
technical build readiness alone does not establish that requirement.

SignPath Foundation provides free signing for eligible open-source projects, subject to its review. Its [conditions](https://signpath.org/terms) require maintained, released, documented OSS and evaluate the reputation of executable projects. A newly published personal project may not be accepted. Review the current conditions before proceeding.

## 1. Complete the local project

- [ ] Review the source, icons, licenses, and build inputs for ownership and redistribution rights.
- [ ] Follow the root README's build instructions on a clean Windows environment and record the results.
- [ ] Confirm the normal and startup executables are built from the checked-in source and manifests.
- [ ] Review the data handling in [PRIVACY.md](../PRIVACY.md), including diagnostics and cursor recovery.
- [x] Confirm the declared maintainer/approver roles: [@praprot-glitch](https://github.com/praprot-glitch) is the sole maintainer and release approver, using self-review with no independent reviewer assigned.
- [ ] Obtain provider acceptance of the declared self-review/self-approval arrangement and configure the actual service permissions.
- [ ] Fill the support/security contacts and verify all public document links.
- [ ] Ensure all people with repository/signing access use MFA.

## 2. Prepare public evidence

The source is provided for public review, and the [release index](https://github.com/praprot-glitch/OpenDwell/releases) is intended for future downloads. Verify the source files and links, then document a real release with an accurate feature description, known limitations, and removal instructions. No public binary release is currently provided. Do not invent download counts, users, contributor history, or independent reviews.

Add a clearly named **Code signing policy** link on the homepage and release/download pages. Keep the unapproved status visible. The attribution in [CODE_SIGNING.md](../CODE_SIGNING.md) is conditional until the Foundation approves and provides signing.

## 3. Prepare the request

Fill [application.md](application.md) using the actual public links and evidence. It is a writing aid, not a copy of the live application form. Confirm the Foundation's [current application page](https://signpath.org/apply) and answer its actual questions. Explain that this is a Windows accessibility tool that simulates user-selected mouse actions; describe privileges and cursor behavior openly.

Review the draft and supporting files before the owner explicitly submits them. No certificate, decision, review duration, or acceptance is promised by this package.

## 4. Configure signing only after approval

Follow the service's agreed setup and [project configuration documentation](https://docs.signpath.io/projects). Set the repository, trusted build system, source-origin verification, artifact rules, CI submitter, and named release approver. Match product/version metadata to the intended artifact inventory. Store tokens in the platform's secret store, never in the repository.

Keep build validation separate from production signing. Use the [release checklist](RELEASE_CHECKLIST.md) for each signed release, and verify the returned signature and provenance before publishing. Retain the current unsigned status until a real signature has been produced and verified.
