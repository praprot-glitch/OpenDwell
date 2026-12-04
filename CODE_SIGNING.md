# Code signing policy

## Current status

This signing-policy draft is for the public repository [praprot-glitch/OpenDwell](https://github.com/praprot-glitch/OpenDwell), with source provided on `main` for public review. Open Dwell has **not been submitted to or approved by SignPath Foundation**. No signing account, certificate, or signed release is claimed by this document. The proposed controls below must be configured and verified before release signing is enabled.

Open Dwell is an independent Windows accessibility application under the MIT license. It is not affiliated with Smartbox. Signing is intended to identify the publisher and establish the source of a release. It does not certify compatibility with every application or replace software security checks.

## People responsible

The repository-owning GitHub account is identified below. It does not establish a legal name, source authorship, reviewer, or signing approver. Replace the remaining role/profile placeholders with real, consenting maintainers before applying; unassigned roles are not existing people or teams.

| Role | Assigned person | Responsibility |
| --- | --- | --- |
| Repository owner | [@praprot-glitch](https://github.com/praprot-glitch) | Controls the project's GitHub repository and repository access. Source-maintenance and signing roles must be confirmed separately. |
| Reviewer | `REVIEWER` — unassigned; `REVIEWER_PROFILE_URL` | Review proposed changes and their effect on input, privileges, privacy, builds, and releases. |
| Release approver | `APPROVER` — unassigned; `APPROVER_PROFILE_URL` | Check the exact release and manually approve or reject its signing request. |

Every maintainer with repository or signing access must use MFA. Role assignments and access changes must be recorded publicly. If one person will fill several roles, disclose that arrangement and agree it with the signing provider; do not describe it as independent review.

## Proposed release controls

The project will sign only its own identified release artifacts, built from the declared repository. Changes to source, dependencies, manifests, build scripts, and workflows must be reviewed before a release is approved. A release must have a version, source commit, build run, validation results, artifact inventory, and hashes.

Release signing will accept artifacts only from the configured trusted build process with verified source origin. Pull requests and test builds must not gain release-signing credentials or request production signatures. Access will be limited to the people and CI identity needed for their roles.

A named approver must check each request manually, including the version and product metadata, source commit, build results, and intended files. Failed checks, unexplained binaries, unresolved provenance, or unassigned roles stop release signing. The signed result must be verified before it is offered as a signed release. Keep signing and build records so a report can be investigated. See the [release checklist](docs/RELEASE_CHECKLIST.md).

## Conditional SignPath attribution

**Do not present the following as an existing sponsorship or signature.** If SignPath Foundation approves the project and the agreed signing service is actually in use, publish this attribution on the homepage and release/download pages:

> Free code signing provided by [SignPath.io](https://signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

Under that route the certificate identifies SignPath Foundation, rather than a personal certificate owned by the maintainer. Final eligibility and signing rules remain subject to the [Foundation's conditions](https://signpath.org/terms). Review the [SignPath project configuration documentation](https://docs.signpath.io/projects) when configuring the service.

## Privacy and reports

Runtime data handling is described in the [privacy policy](PRIVACY.md). Security reports should follow [SECURITY.md](SECURITY.md). No signing policy grants permission to bypass another application's protections, alter antivirus settings, or claim that a third-party application accepts simulated input.
