# Release lines

## Current configuration

The lines are listed in
[Support and qualification](../support-and-qualification.md#framework-release-lines);
`.github/release-policy.json` is their source.
[D-030](../decisions/D-030-release-lines-and-monotonic-publication.md)
records the decision. The branch name of a line is exact: the `x` in
`maintenance/10.x` is literal, not a wildcard. At most one line is the active
owner of a package major.

## Normal release

A release of an active line follows
[Release publication](release-publication.md), started on the branch of the
line; the release policy on `main` decides whether the line may publish the
version.

## Prepare and activate a line

1. Create the branch of the line from the commit of the last release it
   maintains, here `v11.2.0`:

   ```sh
   git push origin "$(git rev-parse 'v11.2.0^{commit}')":refs/heads/maintenance/11.x
   ```

2. In a pull request into `main`, add the line to `lines` of
   `.github/release-policy.json` with state `prepared`:

   ```json
   {
     "sourceRef": "refs/heads/maintenance/11.x",
     "role": "maintenance",
     "packageMajor": 11,
     "channel": "stable-and-prerelease",
     "upstreamStage": "ga",
     "state": "prepared"
   }
   ```

   Raise `revision`. `.github/dependabot.yml` must list every active line;
   while it differs, the job `policy / Check` of the pull request
   fails and its job summary shows the expected file under
   `Expected .github/dependabot.yml`. Copy that file into
   `.github/dependabot.yml` and push it to the pull request.

3. Qualify the line without publishing:

   ```sh
   gh workflow run release-candidate.yml --repo doka-labs/Doka.EntityFrameworkCore.MySql --ref maintenance/11.x -f version=11.2.1 -f qualification-only=true
   ```

4. In a second pull request into `main`, set the state of the line to
   `active`.

A prepared line can be qualified, only an active line can publish. To end a
line, set its state to `inactive` in the same way.

## Stable status and Latest

GitHub marks a release Latest only when it is a stable version strictly newer
than the current Latest; a pre-release or a maintenance release of a lower
version never becomes Latest. So Latest always shows the newest stable
version, also when an older line publishes later. A 10.x maintenance release
remains stable after a stable 11.x exists, but it does not become Latest. If
11.0.2 completes before 11.0.1, the later 11.0.1 is published and does not
replace 11.0.2 as Latest.

## Failure and recovery

### Line rejected by the release policy

**Detect.** `release-policy-check.yml` or the preflight fails with a message
about the line.

**Collect evidence.** The message of the failed job and the policy on `main`:

```sh
gh api repos/doka-labs/Doka.EntityFrameworkCore.MySql/contents/.github/release-policy.json --jq .content | base64 --decode
```

**Act.**

1. Correct the entry of the line or the `VersionPrefix` of its branch in a
   pull request.
2. Start the failed run again.

**Verify.** The policy check passes for the line.

## Ongoing qualification and dependency servicing

Dependabot opens version updates per active line from
`.github/dependabot.yml`; each update runs the CI of its line. Its security
updates go to the default branch only, so the audit of every other line is
what reports a vulnerable dependency there. `dependency-audit.yml` audits `main` every
night, and `maintenance.yml` runs the engine contracts against the newest
published EF Core patch and the integration tests on every engine line once
a week on `main`. `release-lines.yml` dispatches both workloads on every
other active line at its protected head and verifies each run.

`.github/dependabot-template.yml` holds the entries that
`.github/dependabot.yml` repeats for every active line:

- Routine minor and patch updates of NuGet packages share one group; a major
  upgrade stays its own proposal. The limit of two open pull requests allows
  the group and one major proposal at the same time.
- The release policy keeps `Microsoft.Extensions.*`,
  `Serilog.Extensions.Hosting` and `System.IO.Hashing` at the major of their
  line and the EF Core packages at the framework of their line, so the 10.x
  and the 11.x line are serviced independently.
- MySqlConnector proposals inside 3.x are ignored: the minimum stays 2.6.1
  although 3.x is qualified, and a future 4.x is still proposed. Dependabot
  applies this exclusion to security updates as well, so a vulnerable 3.x
  version is reported by the audit and by the MySqlConnector range job of
  `tests-engine.yml`, not by a proposal. The field takes comparisons such as
  `>= 3.0.0, < 4.0.0`; the NuGet range form `[3.0.0, 4.0.0)` stops the update
  job with `illformed_requirement`.
- Database images are proposed monthly as one group and only as patches
  within an engine line; a new engine line is a support decision.

When the support of a line ends, complete an affected publication first, then
set the line to `inactive`; its schedules and Dependabot entries end with the
state. Tags, releases and their evidence stay.

## Primary sources

- [GitHub: Get the latest release](https://docs.github.com/en/rest/releases/releases#get-the-latest-release)
- [GitHub: Managing a branch protection rule](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/about-rulesets)
