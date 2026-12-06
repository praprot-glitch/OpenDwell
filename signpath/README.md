# SignPath workflow setup

Status: an application has been submitted, but SignPath Foundation approval has
not been granted. No Foundation signing identity is configured and no signed
Foundation release is available. The changes here remain local preparation;
provider correspondence is private.

The artifact configuration signs exactly `OpenDwell.exe` and
`OpenDwell-Startup.exe`, built by the workflow from this repository. Both must
have product name `Open Dwell` and product/file version equal to the numeric
four-part `version` parameter. Other documents in the artifact remain unsigned.
The `zip-file` root matches the archive created by `actions/upload-artifact` v4.

## Configure after Foundation approval

1. Link the public repository to the approved SignPath project using the
   GitHub.com trusted build system and the SignPath GitHub App. Give that app
   access only to the project repository needed for signing.
2. Add the configuration in `artifact-configuration.xml` to the SignPath project.
   Configure a signing policy with manual approval for each release, restricted
   to this repository, this workflow, and its protected default branch. The
   Foundation may require its own settings; use the approved policy.
3. Configure GitHub branch protection/rulesets for the default branch. Require
   review of source, build scripts, workflows, artifact configuration, and
   version changes. Use MFA for repository and signing accounts.
4. Create a GitHub environment named `signpath-release`. Add its approved
   reviewers and restrict deployment to the protected default branch. Environment
   protection is configured in repository settings, not created by this YAML.
5. Add the following environment/repository variables using the values supplied
   by the approved SignPath project. All are mandatory; none have sample defaults.

| Variable | Value |
| --- | --- |
| `SIGNPATH_ORGANIZATION_ID` | Approved SignPath organization ID |
| `SIGNPATH_PROJECT_SLUG` | Approved project slug |
| `SIGNPATH_SIGNING_POLICY_SLUG` | Policy that requires release approval |
| `SIGNPATH_ARTIFACT_CONFIGURATION_SLUG` | This project's approved artifact configuration |
| `SIGNPATH_EXPECTED_SIGNER_SUBJECT` | Exact certificate subject approved for the project; obtain it from SignPath rather than guessing it |

6. Store the API token as the GitHub **environment secret** `SIGNPATH_API_TOKEN`.
   Use a submitter identity scoped to the project's policy. Do not commit the
   token, paste it into application documents, or add it to ordinary CI jobs.
7. Test the unsigned `Build and verify` workflow. It builds administrator,
   elevated UIAccess, standard-user UIAccess and Store variants, and tests private/pure logic without launching the GUI,
   and verifies the metadata and manifests. Unsigned UIAccess binaries are
   review artifacts and are not an installable release.
8. Manually run `Request SignPath signing` from the default branch. It checks out
   the exact workflow commit, builds the standard-user UIAccess variant with
   `-UiAccess -UiAccessAsInvoker` on a GitHub-hosted
   Windows runner, checks it, uploads the unsigned input for origin verification,
   requests signing, and waits for approval. Approve only a reviewed commit.
9. After signing, the workflow verifies both executable signatures, the expected
   signer, metadata and UIAccess setting, then stores a signed review artifact.
   Missing configuration, refusal, timeout, or failed verification stops the run;
   there is no unsigned fallback and no automatic GitHub release publication.
10. Complete the documented installation and manual compatibility checks before
    separately approving public release of that exact signed artifact.

The default branch is called `main` in ordinary CI's push trigger. If the future
repository uses a different name, update that trigger in `build.yml`; the signing
workflow derives the default branch from GitHub event metadata.

## Action pins

These commit IDs were resolved from the official repositories' GitHub API tag
references on 2026-12-04. They are immutable pins, not guessed hashes. Review
upstream changes and update these pins deliberately when maintaining the project.

| Action/tag checked | Commit |
| --- | --- |
| `actions/checkout@v4` | `11d5960a326750d5838078e36cf38b85af677262` |
| `actions/upload-artifact@v4` | `ea165f8d65b6e75b540449e92b4886f43607fa02` |
| `SignPath/github-action-submit-signing-request@v3` | `a2c5b60d9c75f073142b653c354b632eedce097b` |

## Official references

- [GitHub trusted build integration](https://docs.signpath.io/trusted-build-systems/github)
- [Artifact configuration examples](https://docs.signpath.io/artifact-configuration/examples)
- [Artifact configuration reference](https://docs.signpath.io/artifact-configuration/reference)
- [SignPath Foundation conditions](https://signpath.org/terms)

Foundation approval and a successful hosted signing run are still required.
The configured artifact currently covers the main EXE and startup launcher;
installer/uninstaller signing needs the provider's approved release pipeline
before it can be claimed as supported. A locally trusted certificate and its
trust-import installer are separate artifacts and are not Foundation-signed
release inputs. Signing and UIAccess do not guarantee compatibility with
Norton or every game, or prevent future security/reputation scans.
