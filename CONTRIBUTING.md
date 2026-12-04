# Contributing

The public repository is [praprot-glitch/OpenDwell](https://github.com/praprot-glitch/OpenDwell), owned by the GitHub account [@praprot-glitch](https://github.com/praprot-glitch). The source is provided here for public review. That account is the sole maintainer and release approver, using self-review; no independent reviewer is assigned. Private support contacts remain unassigned. Before opening the project to contributions, complete the remaining contact fields and provider/account checks in [CODE_SIGNING.md](CODE_SIGNING.md).

## Scope

Open Dwell provides mouse-driven dwell clicking for Windows: click selection, drag/release, progress feedback, toolbar positioning, settings, and an OSK shortcut. Contributions should preserve clear ON/OFF behavior, recovery controls, and user choice. Document application-specific limitations accurately.

Contributed code and assets must be original or have compatible, documented licensing. Keep license notices and identify new dependencies. Do not copy proprietary clicker code or artwork. The project is distributed under the MIT license; submit contributions only if you have the right to distribute them under its terms.

## Change review

Use a focused change with a concrete description of its effect and relevant validation. A maintainer must review pull requests before merging. Changes to input generation, held-button cleanup, cursor ownership/recovery, startup, privileges, dependencies, or the build/release process require explicit review of their effect on users. Describe any new local files, registry writes, or network behavior and update [PRIVACY.md](PRIVACY.md).

Build using the repository's documented instructions. Run the provided checks appropriate to the change and report results, including what was not tested. Built-in self-tests do not establish compatibility with every program. Do not test by disabling protections, evading anti-cheat systems, or modifying third-party software without authorization.

Repository and signing accounts must use MFA. Never commit signing keys, service tokens, personal settings, local logs, application screenshots containing private information, or machine-specific helper scripts. A pull request must not receive production signing credentials.

## Releases and reports

Only assigned maintainers may prepare release artifacts, and the assigned approver must approve each production signing request. Follow the [release checklist](docs/RELEASE_CHECKLIST.md). A local build, CI artifact, or release tag is not proof of an approved signature.

Report ordinary bugs through the [repository issue tracker](https://github.com/praprot-glitch/OpenDwell/issues). Include the Open Dwell version, Windows version, affected application and action, and a short reproduction. Redact personal data from logs. Follow [SECURITY.md](SECURITY.md) for security-sensitive reports; a private reporting contact remains unassigned.
