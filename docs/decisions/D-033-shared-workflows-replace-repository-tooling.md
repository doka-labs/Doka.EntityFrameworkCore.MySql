---
id: D-033
status: implemented
date: 2026-12-06
decision-makers: [Dominic Kalkbrenner]
consulted: []
informed: ["@doka-labs/core-maintainers"]
scope: "Where the checks of a pull request, the release qualification, the publication, and the local repository tooling live"
supersedes: [D-026]
superseded-by: []
amends: [D-018, D-022, D-025, D-030]
amended-by: []
madr-version: "4.0.0"
doka-profile-version: "1.0"
---

# D-033 -- Run verification and releases through the shared workflows

## Context and Problem Statement

D-018, D-022, D-023, D-025, D-026 and D-030 were implemented with tooling this
repository owned: Python modules for evidence, release trust, release lines
and publication, compiled tools for the coverage gate, the decision records
and the repository contract, shell gates, Git hooks, and tests for all of
them. The sibling repositories of the organization need the same checks and
the same release path, and each carried its own variant.

The organization now maintains reusable workflows and their tools in
`doka-labs/workflows`. This repository calls them at one pinned commit for
code style, workflow lint, dependency audit and review, decision records, the
coverage gate, the package check, the API reference, the release policy, the
release lines, the qualification, the release candidate and the publication.

Around the test runs the repository also wrote record files that nothing
read, tested its shell scripts against stand-ins for `dotnet`, `git` and
`docker`, and kept a second way to start the integration databases.

Which parts of this tooling stay in the repository?

## Decision Drivers

- A check that every repository of the organization needs should exist once.
- A release line must be checked with the tool version its workflows pin.
- Repository tooling should exist only where it decides something about the
  shipped packages.
- A contributor should need no software beyond the SDK, Docker, Bash and `jq`
  for the local runs.

## Considered Options

- Call the shared workflows and keep only product-specific test runs
- Call the shared workflows and keep the repository-owned tooling next to them
- Keep the repository-owned tooling as decided in D-025, D-026 and D-030

## Decision Outcome

Chosen option: "Call the shared workflows and keep only product-specific test
runs", because the shared workflows cover the common checks and the release
path, and the removed parts decided nothing about the packages.

The repository keeps the test projects, the scripts under `eng/testing/` that
run them against one engine line or check a dependency range, the
specification contract tool, the runtime smoke applications and
`eng/pre-tag-check.sh`, which fetches the shared tools at the pinned commit.
The samples, the migration deployment and the trimmed applications run as
tests of the integration test project, with the containers that project
starts.
`.github/release-policy.json` and `.github/coverage-policy.json` hold the
repository's values for the shared tools.

Removed are the repository-owned release, evidence, coverage, decision-record
and repository-contract tools with their tests, the local quality gate, the
Git hooks, the record files the test scripts wrote, the tests that ran the
scripts against stand-ins, and the scripts that started Compose for the
samples, the migration deployment and the runtime posture. Checks of commit messages, local links, links in package READMEs,
image pins and script references are not performed until the shared
workflows provide them.

### Consequences

- Good, because one implementation of the common checks and of the release
  path serves every repository of the organization.
- Good, because each release line checks with the tool version it pins.
- Good, because the repository-owned Python code and four compiled tools no
  longer need maintenance.
- Good, because the local runs need no Git hooks and no Python.
- Bad, because a change to a shared check needs a release of the shared
  workflows before this repository can use it.
- Bad, because commit messages, local links, package README links, image pins
  and script references are unchecked until the shared workflows cover them.
- Bad, because D-025, D-026 and D-030 describe tooling that no longer exists
  in this repository; their decisions on what is verified remain, their
  implementation sections are history.

### Confirmation

- Every `uses: doka-labs/workflows/...` line under `.github/workflows/` pins
  the same full commit.
- `./eng/testing/test.sh` passes without the removed tools.
- The specification, integration, sample, migration deployment and runtime
  posture runs pass on the six engine lines.
- `eng/pre-tag-check.sh` passes for the version to release.

## Pros and Cons of the Options

### Call the shared workflows and keep only product-specific test runs

- Good, because nothing is implemented twice.
- Good, because the remaining repository tooling is the part that tests the
  packages.
- Bad, because five checks are missing until the shared workflows provide
  them.

### Call the shared workflows and keep the repository-owned tooling next to them

- Good, because no check is missing during the transition.
- Bad, because two implementations of the same checks can disagree.
- Bad, because the hooks keep requiring an installation step in every working
  copy.

### Keep the repository-owned tooling as decided in D-025, D-026 and D-030

- Good, because the repository does not depend on another repository for its
  release.
- Bad, because every sibling repository repeats the same tooling.
- Bad, because a maintenance line cannot check with a tool version of its own.

## More Information

This decision supersedes D-026 and amends D-018, D-022, D-025 and D-030: what
they verify stays decided, where it is implemented moves to the shared
workflows. D-023 is already superseded by D-025.

### Re-evaluation Triggers

- Re-evaluate the five missing checks when the shared workflows provide a
  commit-message check, a link check, a package README check, an image-pin
  check or a script-reference check.
- Re-evaluate when a release fails because of a defect in the shared
  workflows that this repository cannot work around by pinning.

### Decision History

- 2026-12-05: Decision recorded with status proposed.
- 2026-12-06: Samples, migration deployment and runtime posture run as tests
  of the integration test project; their Compose scripts are removed.
- 2026-12-06: Status changed from proposed to accepted.
- 2026-12-06: Status changed from accepted to implemented.

### Implementation References

- `.github/workflows/ci.yml`
- `.github/workflows/pull-request.yml`
- `.github/workflows/release-candidate.yml`
- `.github/workflows/release-lines.yml`
- `.github/workflows/maintenance.yml`
- `.github/release-policy.json`
- `.github/coverage-policy.json`
- `eng/pre-tag-check.sh`
- `eng/testing/test.sh`
- `docs/release-governance.md`

### Sources

- No external sources; repository evidence only.
