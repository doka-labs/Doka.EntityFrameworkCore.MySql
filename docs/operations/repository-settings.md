# Repository settings

## Repository and default branch

| Setting | Value | Reason |
| --- | --- | --- |
| Visibility | public | secret scanning, private vulnerability reporting, dependency review and CodeQL are free only for public repositories |
| Default branch | `main` | the release line of the newest framework major |
| Merge methods | squash only, title and description of the pull request | one commit per pull request on a linear history |
| Delete branch after merge | on | merged branches leave no stale refs |
| Auto-merge, update branch | on | a pull request can wait for its checks and catch up with `main` |
| Wiki, projects, discussions | off | issues and the documentation in the repository are the only channels |
| Issues | on | the channel of the [support guide](../../SUPPORT.md) |
| Team `core-maintainers` | push | `.github/CODEOWNERS` requests its review on every pull request |

## Code scanning

| Setting | Value | Reason |
| --- | --- | --- |
| CodeQL | default setup for `actions`, `csharp` and `python`, query suite `default`, weekly and on pull requests | finds vulnerable code in the library, the workflows and the specification matrix helper |
| Secret scanning | on, with push protection | a pushed credential is blocked or reported |
| Private vulnerability reporting | on | the private channel of the [security policy](../../SECURITY.md) |
| Dependabot alerts and security updates | on | vulnerable dependencies are reported and updated |

Code scanning uses the default setup with `build-mode: none`; the `actions`
language scans the workflow files themselves. The repository has no
`codeql.yml`: an advanced setup replaces the default setup and would have to
reproduce its languages, schedule and threat model first.
[D-025](../decisions/D-025-public-repository-verification-model.md) records
when to reconsider this.

`secret_scanning_non_provider_patterns` and `secret_scanning_validity_checks`
are off. Both are free for public repositories: the first finds credentials
without a known provider format, the second reports whether a found token is
still valid.

## Actions policy

| Setting | Value | Reason |
| --- | --- | --- |
| Allowed actions | GitHub-owned actions, actions and reusable workflows of `doka-labs`, and the listed patterns, among them `NuGet/login@*` and `ossf/scorecard-action@*` | the workflows use only `actions/*`, `github/codeql-action`, `doka-labs/workflows`, `NuGet/login` and `ossf/scorecard-action` |
| SHA pinning required | on | a workflow cannot run an action by a movable tag |

| Default workflow permissions | `read` | a job gets a write permission only where its workflow declares it |
| Fork pull request workflows | approval required for all external contributors | a workflow run of an outside contributor waits for a maintainer |

`actions/*` and `github/*` need no entry. Every other publisher needs a
pattern before a workflow that references it is merged. Writing the list
through the API replaces all patterns, so every entry that must stay is
repeated:

```sh
gh api repos/doka-labs/Doka.EntityFrameworkCore.MySql/actions/permissions/selected-actions --jq .patterns_allowed
```

An organization policy can restrict the same settings further. Reading it
needs the scope `admin:org`; without it the two commands return `403`, which
means "not verified", not "not restricted":

```sh
gh api orgs/doka-labs/actions/permissions
gh api orgs/doka-labs/actions/permissions/selected-actions
```

GitHub withholds secrets from runs of fork pull requests and issues a
read-only token; the workflows also check out with
`persist-credentials: false`.

## Rulesets and required checks

| Setting | Value | Reason |
| --- | --- | --- |
| Ruleset `main` on the default branch and `maintenance/10.x` | no deletion, no force push, linear history; pull request with one approval, approval of the last push, dismissal of stale approvals, resolved threads, squash only; CodeQL without errors and without high or critical alerts | every change of `main` is reviewed and checked |
| Required checks of the ruleset `main` | `required / Required` and `dependency-review / Review`, against the current head of the line | the gate judges every job of the CI; dependency review runs on every pull request |
| Ruleset `release-tags` on `refs/tags/v*` | no creation, update, deletion or force push | release tags come only from a maintainer |
| Bypass of both rulesets | organization admins, always | the maintainer creates release tags; the push records the bypass |

The ruleset `main` has six rule types: `deletion`, `non_fast_forward`,
`required_linear_history`, `pull_request`, `required_status_checks` and
`code_scanning`. Writing the ruleset through the API replaces the whole rule
array, so a change reads the ruleset, changes one rule and writes all six
back; `strict_required_status_checks_policy` stays on, so a branch that is
behind its line must catch up before its checks count. A check can be selected
only after it has reported once.

`.github/CODEOWNERS` is valid, and `require_code_owner_review` of the ruleset
is off: the file requests a review, it does not block a merge.

| Identifier | Value |
| --- | --- |
| Ruleset `main` | `16526347` |
| Ruleset `release-tags` | `20342589` |
| Maintainer user id | `54367198` (`kdominic89`) |
| GitHub Actions integration id of the required checks | `15368` |

## NuGet environment

| Setting | Value | Reason |
| --- | --- | --- |
| Environment | `nuget` | `release.environment` of `.github/release-policy.json` and of the Trusted Publishing policy |
| Required reviewers | `kdominic89`, self-review allowed | a publication waits for an explicit approval; the only maintainer approves their own runs |
| Deployment branches | selected branches, exactly `main` and `maintenance/10.x` | only a release line can publish |
| Environment secret | `NUGET_USER`, the nuget.org profile name | the user name of the Trusted Publishing policy; no API key is stored |

Writing the environment through the API replaces its whole configuration:
reviewers and the branch policy are stated together, or the one left out is
lost. The publication is irreversible, because a version on nuget.org cannot
be replaced; the reviewer is the last step before the credential.

## NuGet trusted publishing

| Setting | Value | Reason |
| --- | --- | --- |
| Policy owner on nuget.org | `doka-labs` | the owner of every Doka Labs package on nuget.org; the three packages belong to it |
| Repository owner | `doka-labs` | the owner in the token of the publish job |
| Repository | `Doka.EntityFrameworkCore.MySql` | the repository in the token |
| Workflow file | `release-candidate.yml` | the file that defines the publish job |
| Environment | `nuget` | the environment of the publish job |
| Scopes | publishing new packages and new versions of existing packages | every release adds a version to the three existing package IDs |
| State | active, and still active when the release run starts | a policy can start [temporarily active for 7 days](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing) and becomes inactive if nothing is published in that time; the first successful publication makes it permanently active |

## Release settings

| Setting | Value | Reason |
| --- | --- | --- |
| Immutable releases | on, enforced by the organization | a published release cannot change its tag or assets |

GitHub applies immutability only to releases published after it was turned
on. A published immutable release locks its tag and assets, so the release
workflow creates a draft, uploads and reads back all assets, and only then
publishes. Reading the setting needs the repository permission
`Administration: read`, which `GITHUB_TOKEN` does not have; an administrator
checks it, not a workflow. See
[Preventing changes to your releases](https://docs.github.com/en/code-security/how-tos/secure-your-supply-chain/establish-provenance-and-integrity/prevent-release-changes).

## SSH release signer

| Setting | Value | Reason |
| --- | --- | --- |
| `.github/allowed_signers` | the ED25519 key of the maintainer with the principal `54367198+kdominic89@users.noreply.github.com` | `git verify-tag` and the publish job accept only tags signed with a listed key; the release tags carry that address |

## GitHub Pages

| Setting | Value | Reason |
| --- | --- | --- |
| Source | GitHub Actions | `api-reference.yml` deploys the API reference site from the release workflow |
| Environment `github-pages`, deployment branches | selected branches, exactly `main` | the site shows the highest stable version, which `main` releases; no other branch can deploy the site |

## Read-only confirmation

Part of the security model lives in GitHub settings, not in the repository:
a reviewer cannot confirm it from the files, and a fork or a transferred
repository does not inherit it. Each command only reads; the output after it
is what the settings above give.

The account needs the repository role Admin. A fine-grained token limited to
this repository with `Administration: read` is enough for the commands below;
with a classic token `public_repo` is enough. The scope `security_events` is
not a read-only alternative: GitHub documents it as read and write access to
code scanning events.

```sh
gh api repos/doka-labs/Doka.EntityFrameworkCore.MySql --jq '{visibility, default_branch, allow_squash_merge, allow_merge_commit, allow_rebase_merge, delete_branch_on_merge, allow_auto_merge, allow_update_branch, has_wiki, has_projects}'
```

Expected: `"visibility":"public"`, `"default_branch":"main"`,
`"allow_squash_merge":true`, `"allow_merge_commit":false`,
`"allow_rebase_merge":false`, and `true` for the branch deletion, auto-merge
and branch update, `false` for wiki and projects.

```sh
gh api repos/doka-labs/Doka.EntityFrameworkCore.MySql --jq '.security_and_analysis | {secret_scanning: .secret_scanning.status, push_protection: .secret_scanning_push_protection.status, dependabot_security_updates: .dependabot_security_updates.status}'
gh api repos/doka-labs/Doka.EntityFrameworkCore.MySql/private-vulnerability-reporting --jq .enabled
gh api repos/doka-labs/Doka.EntityFrameworkCore.MySql/code-scanning/default-setup --jq '{state, languages}'
```

Expected: `enabled` three times, `true`, and `"state":"configured"` with
`actions`, `csharp` and `python`.

```sh
gh api repos/doka-labs/Doka.EntityFrameworkCore.MySql/actions/permissions/workflow --jq .default_workflow_permissions
gh api repos/doka-labs/Doka.EntityFrameworkCore.MySql/actions/permissions/fork-pr-contributor-approval --jq .approval_policy
gh api repos/doka-labs/Doka.EntityFrameworkCore.MySql/rulesets/16526347 --jq '[.rules[].type]'
```

Expected: `read`, `all_external_contributors`, and the six rule types
`deletion`, `non_fast_forward`, `required_linear_history`, `pull_request`,
`required_status_checks` and `code_scanning`.

```sh
gh api repos/doka-labs/Doka.EntityFrameworkCore.MySql/actions/permissions --jq '{allowed_actions, sha_pinning_required}'
gh api repos/doka-labs/Doka.EntityFrameworkCore.MySql/rulesets --jq '[.[] | {name, target, enforcement}]'
```

Expected: `"allowed_actions":"selected"`, `"sha_pinning_required":true`, and
the rulesets `main` (branch) and `release-tags` (tag), both `active`.

```sh
gh api repos/doka-labs/Doka.EntityFrameworkCore.MySql/environments/nuget --jq '{name, reviewers: [.protection_rules[] | select(.type == "required_reviewers") | .reviewers[].reviewer.login], branch_policy: .deployment_branch_policy}'
gh api repos/doka-labs/Doka.EntityFrameworkCore.MySql/environments/nuget/deployment-branch-policies --jq '[.branch_policies[] | {name, type}]'
gh api repos/doka-labs/Doka.EntityFrameworkCore.MySql/environments/nuget/secrets --jq '[.secrets[].name]'
```

Expected: the reviewer `kdominic89`, `"custom_branch_policies":true`, the
branch policies `main` and `maintenance/10.x` of type `branch`, and
`["NUGET_USER"]`.

```sh
gh api repos/doka-labs/Doka.EntityFrameworkCore.MySql/immutable-releases --jq .
gh api repos/doka-labs/Doka.EntityFrameworkCore.MySql/pages --jq .build_type
gh api repos/doka-labs/Doka.EntityFrameworkCore.MySql/environments/github-pages/deployment-branch-policies --jq '[.branch_policies[] | {name, type}]'
```

Expected: `{"enabled":true,"enforced_by_owner":true}`, `workflow`, and the
branch policy `main` of type `branch`.

The Trusted Publishing policy is shown on nuget.org under **Trusted
Publishing** of the account, with its scopes and whether it is active or only
temporarily active; it has no public API.

## First-publication checklist

- [x] The rulesets `main` and `release-tags` are active as listed.
- [x] Immutable releases are enforced.
- [x] The environment `nuget` has the reviewer, exactly the branches `main`
      and `maintenance/10.x` and the secret `NUGET_USER`.
- [x] GitHub Pages uses GitHub Actions as its source, and the environment
      `github-pages` allows exactly the branch `main`.
- [x] The Trusted Publishing policy on nuget.org names `doka-labs`,
      `Doka.EntityFrameworkCore.MySql`, `release-candidate.yml` and `nuget`,
      allows publishing new versions, and is active when the release run
      starts.
- [x] The signing key of the maintainer is listed in `.github/allowed_signers`.
- [x] Every command of the read-only confirmation shows its expected output.
