# Security policy

## Current status and contact

This is the security-policy draft for [praprot-glitch/OpenDwell](https://github.com/praprot-glitch/OpenDwell), with source provided here for public review. No private security contact, response deadline, or support period has been established.

Before public release, the owner must set `SECURITY_CONTACT` to a monitored private reporting address or configure a private vulnerability-reporting channel. Name its responsible maintainer and link that channel here. Do not publish a contact that has not agreed to receive reports.

## Reporting a concern

Once the private channel is configured, report issues involving unintended clicks, stuck mouse buttons, cursor restoration, privilege handling, startup behavior, release integrity, or exposure of local data. Include a short reproduction, affected version, and expected versus actual behavior. Do not include passwords, signing credentials, or unredacted personal logs.

Please use the private channel for sensitive details once it is configured. Ordinary compatibility problems can go to the [repository issue tracker](https://github.com/praprot-glitch/OpenDwell/issues). Do not post sensitive details there while a private contact is unassigned. A visible button animation or an input API success result does not by itself prove that the target application performed an action.

## Release security

Maintainers must preserve source/build provenance, review signing requests, and verify downloaded signed artifacts before publishing them. Account access must use MFA and the least permissions needed. Exposed tokens must be revoked through the relevant provider; affected release artifacts and signing access must be investigated. Coordinate certificate action with the signing provider where necessary.

The current application requests administrator approval and sends simulated mouse input in the user's desktop session. Users should understand that permissions and target-application behavior affect compatibility. Release signing does not guarantee that any application will accept input or that antivirus software will stop inspecting the program. UIAccess is not enabled by this documentation; any future change needs its own reviewed manifest, installation, signing, and testing work.

## Version support

No public release support matrix exists yet. Before releasing, add the supported Windows versions, the current maintained Open Dwell version, and a contact for reports. Do not describe a locally tested configuration as a support guarantee.
