# SignPath Foundation application draft

**Historical application draft; provider approval has not been granted.** The initial application has already been submitted and reviewed. Keep correspondence private and use this draft only as supporting material for a future, evidence-based reapplication. Replace every uppercase placeholder with a true value and remove editorial notes before reuse. This is not a representation that the live application form has these exact fields.

The source was first published on 2026-12-05 and is provided on default branch `main` for public review. A successful public source build is linked below. The project is new and has no public binary release, established community reputation, or SignPath approval.

This file is public. Supply any private application name and email directly in the Foundation's form; do not put them in this document. The public GitHub account's sole-maintainer and approver roles are declared below; provider acceptance and account configuration remain pending.

## Project

Project name: Open Dwell

Short description:

Open Dwell is a free, independent Windows accessibility application that turns a stationary mouse pointer into a selected mouse action after an adjustable dwell. Its floating toolbar provides left click, right click, double click, drag/release, power controls, an on-screen keyboard shortcut, and settings. It is intended for people who benefit from using pointer movement instead of repeatedly pressing physical mouse buttons.

License: MIT. Verify the project's LICENSE file and the origin of all assets before submission.

Public source repository: [praprot-glitch/OpenDwell](https://github.com/praprot-glitch/OpenDwell)

Project homepage: [repository README](https://github.com/praprot-glitch/OpenDwell#readme).

Public release/download page: [release index](https://github.com/praprot-glitch/OpenDwell/releases) — intended for future downloads; no public binary release currently provided.

Code signing policy: [CODE_SIGNING.md](https://github.com/praprot-glitch/OpenDwell/blob/main/CODE_SIGNING.md)

Privacy policy: [PRIVACY.md](https://github.com/praprot-glitch/OpenDwell/blob/main/PRIVACY.md)

Security/reporting policy: [SECURITY.md](https://github.com/praprot-glitch/OpenDwell/blob/main/SECURITY.md) — private contact remains unassigned.

Issue tracker: [GitHub issues](https://github.com/praprot-glitch/OpenDwell/issues)

## Maintainers and ownership

Repository owner: GitHub account [@praprot-glitch](https://github.com/praprot-glitch). This identifies the repository account, not a legal name or source author.

Source maintainer: [@praprot-glitch](https://github.com/praprot-glitch), confirmed as the project's sole maintainer.

Owner contact: `OWNER_CONTACT` — unassigned.

Review arrangement: self-review by [@praprot-glitch](https://github.com/praprot-glitch). **No independent reviewer is assigned.**

Release approver: [@praprot-glitch](https://github.com/praprot-glitch). Signing-service permissions have not been configured.

Repository ownership evidence: [the public repository](https://github.com/praprot-glitch/OpenDwell) has been created in the `praprot-glitch` account. This is not a statement that SignPath has verified ownership or identity.

MFA status: **Not verified** for repository or SignPath account access. The maintainer/approver roles are declared here; service configuration and provider permission setup remain pending.

Role overlap: one maintainer self-reviews the work and would manually approve signing requests. This single-person self-review/self-approval arrangement is subject to the Foundation's acceptance. It is not independent review, and no production signing request or service approval is claimed.

## Release and community evidence

First public source publication: 2026-12-05, in [praprot-glitch/OpenDwell](https://github.com/praprot-glitch/OpenDwell). This was source publication, not a binary release.

First/latest public binary release: **None.** No release tag, versioned binary download, or signed release is claimed. The prepared source version is `1.0.0`, with executable file/product metadata `1.0.0.0`.

User/community or other verifiable reputation evidence: **None established for this new project.** No adoption statistics, community endorsements, or prior public release history are claimed.

Recent source/build evidence: [source commit `2cc7a51726f633ec43bc3fb3f1ba139cdd1f9354`](https://github.com/praprot-glitch/OpenDwell/commit/2cc7a51726f633ec43bc3fb3f1ba139cdd1f9354) and the successful CI run below. No independent maintainer-review history is claimed by these links.

The unsigned CI artifacts are review candidates, not a public binary release or evidence that the Foundation's released-software criterion has been met.

## Build and signing plan

The project plans to build Windows artifacts from its public source and declared build scripts, record the source commit and CI run, validate the result, and require a named maintainer's manual approval for each release-signing request. Service configuration is pending approval and must not be described as already active.

Build instructions: [Build from source](https://github.com/praprot-glitch/OpenDwell#build-from-source).

Build workflow and CI provider: GitHub Actions, [Build and verify workflow](https://github.com/praprot-glitch/OpenDwell/blob/main/.github/workflows/build.yml), with separate administrator and optional UIAccess build jobs.

Latest verified public build and validation evidence: [successful run `47447181722`](https://github.com/praprot-glitch/OpenDwell/actions/runs/47447181722) for source commit `2cc7a51726f633ec43bc3fb3f1ba139cdd1f9354`. Both administrator and optional UIAccess source builds passed compilation, private/pure tests, metadata/manifest verification, and unsigned artifact upload. These checks do not prove signed/installed UIAccess or protected-application compatibility.

Proposed signing artifacts: `OpenDwell.exe` (main application and same-binary cursor-recovery child) and `OpenDwell-Startup.exe` (optional sign-in launcher). The uploaded archive also includes unsigned license, privacy, installation, signing-policy, security and release-review documentation.

Initial prepared product/version metadata: product name `Open Dwell`, file/product version `1.0.0.0` in both executables. The version is controlled by the repository's `VERSION` file and must match the signing request and artifact restrictions.

Dependency inventory: Windows and Microsoft .NET Framework system libraries; no NuGet or third-party runtime package. Application/launcher/scripts and project-created icon are MIT-licensed. Icon-generation source is included under `tools/`. Review this inventory if dependencies change.

## Behavior requiring review

The current desktop runtime requests normal Windows administrator approval. It observes mouse/window state and sends simulated mouse events using Windows APIs. It keeps local settings and optional diagnostics, offers optional startup after sign-in, and temporarily renders dwell feedback as a native cursor with a recovery process. Its default build does not enable UIAccess. The build script also prepares a separate optional UIAccess candidate for signing; that candidate cannot be launched unsigned and has not been validated as a signed protected installation. The privacy policy describes these behaviors and local files.

The runtime has no telemetry, account system, built-in updater, or network client in the reviewed source. Do not promise that signing will stop antivirus inspection, allow control of protected applications, or provide compatibility with all games. A UIAccess release requires trusted signing, protected deployment, and interactive validation, including recovery-child startup and cleanup.

## Request

We would like the Foundation to review this open-source accessibility project for eligibility for its free code-signing service. We understand that approval is discretionary and that the certificate would identify SignPath Foundation. We will follow the agreed source-origin, account-access, and release-approval controls if accepted.

## Open eligibility and account items

- **Released form:** the [Foundation's conditions](https://signpath.org/terms) require software already released in the form to be signed. Open Dwell has public source, unsigned CI review artifacts and an [unsigned Windows installer](https://storybookforall.com/dwell-clicker). Disclose the project's new status and exact release provenance before claiming eligibility.
- **MFA:** repository and SignPath account MFA status has not been verified in this draft. Confirm the required account setup before claiming compliance; do not include passwords, recovery codes, or tokens in public documents.
- **Provider acceptance of roles:** [@praprot-glitch](https://github.com/praprot-glitch) is the sole maintainer and release approver. Self-review/self-approval is disclosed; no independent reviewer is assigned. The Foundation must accept the arrangement, and the actual signing-service roles and permissions remain unconfigured.
- **Application contact:** the owner supplies contact details privately to the provider. They are intentionally omitted from this public template. A private project security contact is also unassigned.

This draft does not claim that these items have been completed or that this new project will be accepted.

Submitted by: `SUBMITTER_NAME_AND_ROLE`

Owner review completed on: `REVIEW_DATE`

Submission status: track the actual request and provider correspondence privately. This retained template does not establish provider approval.
