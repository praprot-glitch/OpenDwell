# SignPath Foundation application draft

**Not submitted. Not approved.** Replace every uppercase placeholder with a true value and remove editorial notes before using this text. This is not a representation that the live application form has these exact fields.

The source is provided on default branch `main` for public review. The document/workflow links below identify the source and policies in this repository. No successful public build run, binary release, or SignPath approval is established by these links.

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

Source author/maintainer assignment: **not confirmed in this draft**.

Owner contact: `OWNER_CONTACT` — unassigned.

Reviewer: `REVIEWER`, `REVIEWER_PROFILE_URL`

Release approver: `APPROVER`, `APPROVER_PROFILE_URL`

Repository ownership evidence: [the public repository](https://github.com/praprot-glitch/OpenDwell) has been created in the `praprot-glitch` account. This is not a statement that SignPath has verified ownership or identity.

MFA and role setup evidence: `MFA_AND_ROLES_STATUS`

If the same person will fill several roles, explain the arrangement truthfully here: `ROLE_OVERLAP_EXPLANATION`. Do not claim independent review unless it happened.

## Release and community evidence

First public release: `FIRST_PUBLIC_RELEASE_URL_AND_DATE`

Latest maintained release: `LATEST_RELEASE_URL_AND_VERSION`

User/community or other verifiable reputation evidence: `REPUTATION_EVIDENCE`

Recent maintenance and reviewed changes: `MAINTENANCE_EVIDENCE`

If the project is new, say so plainly. Leave no fabricated adoption statistics or history in the request.

## Build and signing plan

The project plans to build Windows artifacts from its public source and declared build scripts, record the source commit and CI run, validate the result, and require a named maintainer's manual approval for each release-signing request. Service configuration is pending approval and must not be described as already active.

Build instructions: [Build from source](https://github.com/praprot-glitch/OpenDwell#build-from-source).

Build workflow and CI provider: GitHub Actions, [build workflow](https://github.com/praprot-glitch/OpenDwell/blob/main/.github/workflows/build.yml), provided for public review. A verified successful public run remains pending.

Successful public build and validation evidence: https://github.com/praprot-glitch/OpenDwell/actions/runs/47446715090 for source commit `32268380cf006bc82b51e64dc2ed2707940211af`. Both administrator and optional UIAccess source builds passed compilation, private/pure tests, metadata/manifest verification, and unsigned artifact upload. These checks do not prove signed/installed UIAccess or protected-application compatibility.

Proposed signing artifacts: `OpenDwell.exe` (main application and same-binary cursor-recovery child) and `OpenDwell-Startup.exe` (optional sign-in launcher). The uploaded archive also includes unsigned license, privacy, installation, signing-policy, security and release-review documentation.

Initial prepared product/version metadata: product name `Open Dwell`, file/product version `1.0.0.0` in both executables. The version is controlled by the repository's `VERSION` file and must match the signing request and artifact restrictions.

Dependency inventory: Windows and Microsoft .NET Framework system libraries; no NuGet or third-party runtime package. Application/launcher/scripts and project-created icon are MIT-licensed. Icon-generation source is included under `tools/`. Review this inventory if dependencies change.

## Behavior requiring review

The current desktop runtime requests normal Windows administrator approval. It observes mouse/window state and sends simulated mouse events using Windows APIs. It keeps local settings and optional diagnostics, offers optional startup after sign-in, and temporarily renders dwell feedback as a native cursor with a recovery process. Its default build does not enable UIAccess. The build script also prepares a separate optional UIAccess candidate for signing; that candidate cannot be launched unsigned and has not been validated as a signed protected installation. The privacy policy describes these behaviors and local files.

The runtime has no telemetry, account system, built-in updater, or network client in the reviewed source. Do not promise that signing will stop antivirus inspection, allow control of protected applications, or provide compatibility with all games. A UIAccess release requires trusted signing, protected deployment, and interactive validation, including recovery-child startup and cleanup.

## Request

We would like the Foundation to review this open-source accessibility project for eligibility for its free code-signing service. We understand that approval is discretionary and that the certificate would identify SignPath Foundation. We will follow the agreed source-origin, account-access, and release-approval controls if accepted.

Submitted by: `SUBMITTER_NAME_AND_ROLE`

Owner review completed on: `REVIEW_DATE`

Submission status: **Not submitted** — update only after the owner has actually submitted the request.
