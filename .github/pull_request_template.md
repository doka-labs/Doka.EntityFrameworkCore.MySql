## Summary

- change summary:
- why now:
- risk and rollback:

## Governance Impact

Use `unchanged` or `changed` for every row. A changed contract requires a
concise impact description and links to the corresponding tests or documents.

| Contract | Disposition | Impact and evidence |
| --- | --- | --- |
| Diagnostics categories and `MySqlEventId` values |  |  |
| Engine-difference handling and supported-engine policy |  |  |
| Public API shape |  |  |

## Evidence Impact

Use `unchanged` or `changed` for every row. Describe how changed evidence paths
are validated in this PR.

| Evidence path | Disposition | Impact and evidence |
| --- | --- | --- |
| Benchmark evidence |  |  |
| Compatibility evidence |  |  |
| Release-candidate evidence |  |  |

## Validation

Use `passed`, `not applicable`, or `pending` for every row. A `passed` result
must identify where it ran. `Not applicable` requires a change-specific reason.
Resolve every `pending` row before marking the PR ready for review.

The CI of a pull request runs `.github/workflows/ci.yml`: code style, workflow
lint, release policy, decision records and the architecture document, the
unit and functional tests, the specification and integration tests and the
samples on six engine lines, the engine contracts (migration deployment,
trimmed runtime, EF Core range, MySqlConnector range), coverage, pack and
the package check. The required check `required / Required` judges all of
them; link its result.

Applicability:

- `./eng/testing/test.sh`: source, test, build, engineering-tool, or workflow changes.
- `./eng/testing/test-integration.sh`: database-visible behavior, engine differences,
  containers, migrations, scaffolding, networking, or integration fixtures.
- `./eng/testing/test-runtime-posture.sh --up-test-down`: runtime posture, trimming,
  deployment, packaging, or runtime dependency changes.
- Local commands below: record applicable targeted verification; the shared
  workflow supplies the complete automated qualification result.

| Validation | Status | Evidence or rationale |
| --- | --- | --- |
| `ci.yml` via `required / Required` |  |  |
| `./eng/testing/test.sh` |  |  |
| `./eng/testing/test-integration.sh` |  |  |
| `./eng/testing/test-runtime-posture.sh --up-test-down` |  |  |
| Other targeted checks |  |  |

Release-only source/version binding, candidate assembly and attestation,
personal signed tagging, and approved publication belong to the release run.
An ordinary PR does not require a published release or hosted candidate seal.
Changes to these boundaries need targeted regression evidence in this PR.
