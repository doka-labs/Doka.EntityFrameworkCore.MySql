# Contributing

General contribution rules are in the [Doka Labs contributing guide](https://github.com/doka-labs/.github/blob/main/CONTRIBUTING.md).
This file adds what applies to Doka.EntityFrameworkCore.MySql only.

The applied [engineering standards](docs/engineering-standards.md) define the
rules of this repository and its deliberate test, audit and release
baselines.

## Prerequisites

- The exact [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)
  pinned in [`global.json`](global.json)
- [Docker](https://docs.docker.com/get-docker/), required for the MySQL and
  MariaDB specification, integration, sample, engine-contract and benchmark
  runs
- Bash, `jq` and Python 3, which the test scripts use

The repository tracks its canonical `commit-msg`, `pre-commit`, and `pre-push`
hooks under `.githooks`. Git intentionally does not activate hooks from a clone,
so enable them once for each working copy:

```bash
./eng/install-git-hooks.sh
```

The installer sets only this repository's local `core.hooksPath`. It refuses to
replace a different contributor-owned hook path.

- `commit-msg` requires an ASCII Conventional Commit subject of at most 72
  characters, one rationale bullet, a blank line, and one or more change
  bullets. Wrapped bullet lines use two spaces. For example:

  ```text
  fix(provider): harden resource identity

  - Incomplete endpoint identity allowed unrelated databases to share state.

  - Include the normalized transport endpoint in the cache key.
  - Cover distinct and equivalent endpoints with regression tests.
  ```

- `pre-commit` runs `./eng/quality-gates.sh --fast`. This no-network gate checks
  code style, unnecessary usings, the build and the repository contract against
  existing restore assets.
- `pre-push` runs the complete `./eng/quality-gates.sh`, which adds a restore,
  the README snippets and the migration model of the sample.

Run `dotnet restore Doka.EntityFrameworkCore.MySql.slnx --tl:off` once before
the first commit in a fresh clone. Git's standard `--no-verify` option remains
available for an explicit emergency bypass; the CI remains authoritative.

## Build

```bash
dotnet build Doka.EntityFrameworkCore.MySql.slnx
```

Compiler, analyzer, formatting, trim-analysis, and AOT-analysis diagnostics must remain warning-free.

Local restores retain package vulnerability warnings (`NU1901`-`NU1904`) so
new advisories do not block unrelated development. CI builds restore the
lockfiles in locked mode, and the nightly dependency audit fails on an
advisory of any severity. Audit failures (`NU1900`/`NU1905`) remain errors.

Shared compiler, audit, output and version settings live in
`Directory.Build.props`. Shipping-package metadata, XML documentation, symbols
and private public-API analyzers live in `src/Directory.Build.props`, which
explicitly imports the root settings. The solution's `config` folders expose
these files alongside Docker and local test configuration.

## Tests

**Unit and functional tests** (no Docker required):

```bash
./eng/test.sh
```

This runs unit and functional tests with `--no-build --no-restore` after a single restore and build pass.

**Integration tests** (requires Docker):

```bash
./eng/test-integration.sh
```

The test assembly starts isolated containers on dynamic ports for every active
LTS target, waits for database readiness, runs the live tests, and removes
every owned container. No database service needs to be running before the
command starts.

For a representative subset, scope the target selection:

```bash
DOKA_INTEGRATION_TARGETS=mysql84,mariadb118 ./eng/test-integration.sh
```

Use `./eng/test-integration.sh --up-test-down` only when an explicit Compose stack is useful for debugging. That mode exposes the documented host ports and removes the stack plus its volumes after the run. External targets remain available through the `DOKA_<TARGET>_CONNECTION_STRING` variables. MySQL 8.0 is not part of the supported release matrix; its retained legacy tests require both an explicit `mysql80` selection and an external connection string.

Specification and standalone live functional tests execute exactly one target
per test-host process. The shared C# target resolver selects `mariadb123` when
`DOKA_SPEC_TEST_TARGET` is absent locally, so Rider and native MTP `dotnet test`
use the same repository default without VSTest `.runsettings`. An explicit
target overrides that local default; blank or unsupported values remain errors.
CI requires an explicit target. See the
[local specification-test target](docs/guides/ide-integration.md#local-specification-test-target).

For example, select MySQL 8.4 explicitly:

```bash
DOKA_SPEC_TEST_TARGET=mysql84 dotnet test \
  --project tests/Doka.EntityFrameworkCore.MySql.Functional.Tests/Doka.EntityFrameworkCore.MySql.Functional.Tests.csproj \
  --filter "FullyQualifiedName~Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.|Category=Spec|Category=Live"
```

Accepted specification targets are `mysql84`, `mysql97`, `mariadb1011`,
`mariadb114`, `mariadb118`, and `mariadb123`. Set
`DOKA_SPEC_TEST_CONNECTION_STRING` together with
`DOKA_SPEC_TEST_SERVER_VERSION` only when validating an external database.
The CI runs every test in the `Specification` namespace,
every provider adapter marked `Category=Spec`, and the standalone
`Category=Live` tests in six independent processes, one for every accepted
target, for pull requests and release candidates. The category includes the
runtime-migration adapter that resides in EF Core's namespace because its
generated source resolves the test context there.

For the complete local matrix, use the repository runner. It builds once,
starts a separate test host and test-owned container for every target in the
versioned specification contract, and validates each target's TRX result:

```bash
./eng/test-spec-matrix.sh
```

No per-workstation Rider configuration is required for the container-owned
MariaDB 12.3 LTS default. For repeated IDE stress runs, avoid starting and stopping
Testcontainers on every iteration: start the selected Compose service once and
configure Rider to use that external endpoint. For MariaDB 12.3, for example:

```bash
docker compose -f docker/compose.yml up -d --wait mariadb123
```

Set the endpoint and version in Rider for that service. The shared resolver
already supplies the matching `mariadb123` target locally; include it explicitly
when a saved configuration should be self-contained:

```text
DOKA_SPEC_TEST_TARGET=mariadb123
DOKA_SPEC_TEST_CONNECTION_STRING=Server=127.0.0.1;Port=33071;Database=doka_provider;User ID=root;Password=root_password;Allow User Variables=true
DOKA_SPEC_TEST_SERVER_VERSION=mariadb:12.3.3
```

Stop the service with `docker compose -f docker/compose.yml stop mariadb123`
after the stress run. Testcontainers Resource Reaper remains enabled for
ordinary test-owned containers, as its official guidance recommends. The
experimental Testcontainers reuse mode is not part of the repository test
contract because it disables Resource Reaper cleanup.

Rider documents both project-stored run configurations and per-configuration
environment variables. Use these environment overrides with the shared target
resolver on this native MTP line; VSTest `.runsettings` do not supply its defaults:

- <https://www.jetbrains.com/help/rider/Run_Debug_Configuration.html>
- <https://youtrack.jetbrains.com/projects/MPS/articles/SUPPORT-A-2390/How-to-configure-Test-Runner-Environment-Variables-for-Unit-Test-projct-in-JetBrains-Rider>
- <https://dotnet.testcontainers.org/api/resource_reaper/>
- <https://dotnet.testcontainers.org/api/resource_reuse/>

The specification contract is stricter than a passing aggregate test count:

```bash
bash eng/testing/check-spec-contract.sh
bash eng/testing/check-spec-discovery.sh
bash eng/testing/check-spec-results.sh mysql84 artifacts/spec-tests/mysql84
```

The first two commands validate the exact EF Core patch inventory, monotonic
provider mapping baseline, fixtures, and discovered test IDs. The TRX command
rejects missing, duplicate, failed, unexpected, or undeclared skipped results.

Coverage is measured across unit, functional, specification, and integration
tests. The provider, spatial, and cache assemblies have independent line and
branch floors in `.github/coverage-policy.json`, with additional floors for
risk-critical provider and spatial classes; the job `coverage` of the CI
judges the merged reports of a run.

**Runtime-posture smoke** executes provider/spatial ordinary and full-trim
builds, and standalone-cache ordinary, full-trim, and NativeAOT builds:

```bash
./eng/test-runtime-posture.sh --up-test-down
```

The cache's native publish requires the host platform's NativeAOT toolchain.
Every published smoke binary is executed against MySQL 8.4 before runtime
evidence is accepted. Provider NativeAOT remains deferred under
[D-017](docs/decisions/D-017-nativeaot-smoke-deferred.md); the EF-free cache's
separate success does not establish provider NativeAOT support.

**Benchmarks** are started explicitly with BenchmarkDotNet and are no gate;
see [Benchmarks](benchmarks/README.md) for targets, profiles and commands:

```bash
docker compose -f docker/compose.yml up -d --wait mysql84
dotnet run --project benchmarks/Doka.EntityFrameworkCore.MySql.Benchmarks -c Release -- \
  --filter '*ProviderWorkloadBenchmarks*' --artifacts <fresh-results-directory>
docker compose -f docker/compose.yml down --volumes
```

A release follows [Release publication](docs/operations/release-publication.md);
`./eng/pre-tag-check.sh` is its local check before the tag. Never use
`git push --tags` for a release.

**Test conventions** that apply to this repository in addition to the general
ones:

- Every integration test class that uses a live database MUST carry `[IntegrationDatabaseTest]`. A fixed target uses `[RequiresDatabaseTargetFact(IntegrationDatabaseTarget.X)]`; a selected-target theory uses `[MemberData]`, plus `[RequiresSupportedDatabaseTargetTheory]` when it excludes unsupported targets. Do not use an unconditional `[Fact]` for target-specific work, so a scoped matrix run only executes tests for provisioned targets. Method-name suffix `_on_<target>` is the usual but not mandatory cue; the attribute or theory data is the source of truth.
- New and changed tests should separate `// Arrange`, `// Act`, and `// Assert` with blank lines. Keep one behavior and one Act phase per test; use separate tests for distinct positive and negative cases. Share expensive database setup through a fixture only when each test remains independent and filtered runs still work.
- Add a short WHY comment when a non-obvious test setup, ordering constraint, or provider behavior would otherwise be easy to break. Do not add comments that merely restate the next statement.
- Use `[MemberData]` or `[InlineData]` for independently repeatable inputs so
  Rider reports and reruns each case. A roundtrip or cancellation-recovery test
  may require several dependent steps: keep those steps in one Act phase and
  explain the dependency. Multiple assertions on the same result are expected.
- A thin engine-selection wrapper may delegate the entire scenario to a helper.
  Keep the meaningful AAA phases in that helper rather than adding empty phases
  to the wrapper. Exception-capture assertions such as `Assert.Throws` may serve
  as the single Act; inspect the captured exception in Assert.
- When synchronous behavior is the contract under test, keep that call and put
  `// ReSharper disable once MethodHasAsyncOverload` immediately before it,
  together with a short WHY comment. Do not suppress an entire file or method.
- Prefer an existing typed `DbSet<TEntity>` for homogeneous entity arrays.
  This avoids the covariant `TEntity[]` to `object[]` conversion of
  `DbContext.AddRange(params object[])` without copying the array.
- Organize large test classes into topic partials and separate their fixtures,
  model definitions, and infrastructure. Preserve the test class identity and
  fixture lifetime. Centralize `IntegrationTestEnvironment.GetConnectionString`
  calls: its caller file owns the isolated schema, so moving only one call to
  a new partial can accidentally create a second schema.
- Shared fixtures initialize only the requested engine and retain failed setup
  tasks. Tests may share immutable seed data, but must own mutable state and
  cleanup. Filtered Rider runs must work without another test running first.
- Keep inherited EF specification tests aligned with their upstream contracts.
  Review Doka overrides and helpers individually when changing test structure.
- Any raw-SQL helper that interpolates an identifier into backticked DDL (e.g. `` $"DROP TABLE IF EXISTS `{name}`;" ``) must backtick-escape the interpolated value with `name.Replace("`", "``", StringComparison.Ordinal)` so the helper is safe-by-construction, regardless of caller-supplied input. The `EF1002` analyzer is enforced in unit and functional tests; it is suppressed only under `tests/Doka.EntityFrameworkCore.MySql.Integration.Tests/**` where fixture-controlled DDL is expected.
- Culture-sensitive string comparison analyzers (`CA1304/1307/1309/1311`) are enforced in all test projects. When a test deliberately uses `string.ToUpper()` / `ToLower()` / `Equals` inside an `IQueryable` expression tree (where EF translates the call server-side and the CLR culture never applies), suppress the warnings per-line with `#pragma warning disable CA1304, CA1311` + `#pragma warning restore CA1304, CA1311` plus a short rationale comment.

## Required engineering gates

The required check `required / Required` judges these jobs of
`.github/workflows/ci.yml`; `dependency-review / Review` is required as well.
The commands reproduce them locally from the repository root.

| Gate | Local command |
| --- | --- |
| Code style | `dotnet format Doka.EntityFrameworkCore.MySql.slnx style --severity warn --verify-no-changes --no-restore` and `dotnet format Doka.EntityFrameworkCore.MySql.slnx style --diagnostics IDE0005 --severity hidden --verify-no-changes --no-restore`; `./eng/quality-gates.sh` runs both with the build and the repository contract |
| Repository tests | `./eng/test.sh` |
| Specification tests | `./eng/test-spec-matrix.sh` |
| Integration tests and samples | `./eng/test-integration.sh` and `./eng/test-examples.sh` |
| Engine contracts | `./eng/test-migration-deployment.sh`, `./eng/test-runtime-posture.sh --up-test-down`, and `./eng/testing/test-efcore-matrix.sh` and `./eng/testing/test-mysqlconnector-matrix.sh` with the environment of a row of `.github/workflows/tests-engine.yml` |
| Coverage | after the test commands, from a checkout of `doka-labs/workflows`: `python3 -I tools/coverage/coverage.py --reports /path/to/Doka.EntityFrameworkCore.MySql/artifacts --policy /path/to/Doka.EntityFrameworkCore.MySql/.github/coverage-policy.json --release-policy /path/to/Doka.EntityFrameworkCore.MySql/.github/release-policy.json` |
| Decision records | `docker run --rm --network none --volume "${PWD}:/work:ro" ghcr.io/kdominic89/madr-check@sha256:9a43142724a448422d145a1695ff6adbbb7a9fab665a70c2c62b37ed727ab854 validate --profile doka docs/decisions` |
| Architecture document | after the restore under [Build](#build): `docker run --rm --network none --volume "${PWD}:${PWD}:ro" --volume "${HOME}/.nuget/packages:${HOME}/.nuget/packages:ro" --workdir "${PWD}" ghcr.io/kdominic89/as-built-dotnet@sha256:88bbc7c38b970c9100a648435a6a383044885f0ea81ebef22d3cf98736e99ffd check docs/architecture.md`; with `write` instead of `check` and a writable mount of the checkout, it updates the blocks it owns |
| Release policy | from a checkout of `doka-labs/workflows` next to this one: `python3 -E -s -m tools.release_lines check --root ../Doka.EntityFrameworkCore.MySql --line refs/heads/main` |
| Workflow lint | `actionlint`, `zizmor --offline --persona=regular .github/workflows` and `shellcheck --severity=warning --external-sources $(git ls-files '*.sh')` |
| Pack and package check | `dotnet pack src/<package>/<package>.csproj --configuration Release` for each of the three projects under `src/`; the package check itself runs only in CI |

## Product rules

**Code style.**

- Follow the existing naming, formatting, and layout conventions in the codebase.
- Use the repository `.editorconfig` and existing Rider-formatted code as the layout reference. Do not run `dotnet format whitespace`; its output does not match the repository's Rider layout.
- Treat IDE cleanup as a semantic change when it modifies members. Keep
  convention-mapped EF scalar properties writable in translation-only fixtures:
  their setters can be required for model discovery even without test writes.
- All code comments must be in English.
- Document public APIs with XML comments and add documentation for internal APIs when it helps IDE users understand a non-obvious contract. Explain non-obvious implementation choices with short WHY comments rather than narrating the code.
- Require an explicit `CancellationToken` argument on Doka-owned asynchronous
  operations and forward the caller's token through cancellable work. Use
  `CancellationToken.None` explicitly only when the entry point supplies no token
  or the operation must deliberately finish without cancellation. Preserve the
  upstream signatures of EF Core and .NET overrides, interface implementations,
  test entry points and benchmark hooks. Cleanup-only helpers that must finish
  despite cancellation remain token-less with a short WHY comment. Synchronous
  deferred async-query factories receive the token at enumeration instead.
- Leave a blank line after control-flow blocks and multiline variable
  initializations. Leave a blank line before `return`, except in a block
  containing only two lines of code. Use blank lines to separate logical groups.
- Shared nullable, warning and code-style rules are configured in the root
  `Directory.Build.props`. Shipping XML documentation and public-API analyzers
  are scoped in `src/Directory.Build.props`; production projects declare their
  trim and AOT analysis settings.
- `Doka.Caching.MySql` stays free of EF Core and of the provider.
- A database image is pinned only in `docker/compose.yml`.
- A new log event, activity, metric or tag is added to
  `docs/operations/observability-contract.json` in the same pull request.
- A change of the code that changes a block `as-built` owns in
  `docs/architecture.md` updates the document with `as-built write` in the
  same pull request.
- Do not add third-party library dependencies without first opening an issue to discuss the rationale.
- Engine differences must flow through the internal `EngineProfile` model; avoid ad-hoc version checks across unrelated subsystems.

**Pull requests.**

- A pull request targets the branch of the release line it changes, normally
  `main`.
- New translation, type-mapping, migration DDL, or scaffolding paths must include both unit / functional tests and -- where behavior is engine-specific -- live integration tests against the relevant MySQL and MariaDB containers.
- The build and all applicable test suites must be green before requesting
  review.
- Complete every governance, evidence, and validation row in the PR template.
  Use `not applicable` only with a change-specific rationale; an unchecked or
  unexplained validation surface is not a reviewable disposition.

**Review requirements.**

Review is conducted on the exact pull-request head. An approval does not carry
forward across a material source, test, dependency, workflow, generated-file,
or evidence change.

The reviewer checks, as applicable:

- whether the change solves the stated problem without unrelated surface;
- public API compatibility and package impact;
- engine-family and supported-version behavior;
- positive, negative, regression, and live-test coverage;
- SQL safety, trust boundaries, privacy, dependency, and release implications;
- performance and allocation impact on provider hot paths;
- documentation, ADR, changelog, and operational consistency; and
- whether the supplied validation evidence was produced by the reviewed bytes.

A pull request is acceptable only when every applicable required check passes,
the PR template has no pending row, requested changes and findings are
resolved, and the reviewer records approval for the current head. A reviewer
must not treat machine-generated confidence or a green check as a substitute
for inspecting the affected contract.

The repository does not claim the OpenSSF Gold two-person-review criterion
until history demonstrates that at least half of proposed modifications were
reviewed before release by someone other than the author. The current role and
continuity status is recorded in the
[Doka Labs governance](https://github.com/doka-labs/.github/blob/main/GOVERNANCE.md).

**Public API changes.**

Public-API drift is tracked mechanically via `Microsoft.CodeAnalysis.PublicApiAnalyzers` (see ADR D-008). Two text files per src project carry the current contract:

- `PublicAPI.Shipped.txt` -- immutable snapshot of the public API as of the most recent release. Edited only at release time by merging the unshipped delta.
- `PublicAPI.Unshipped.txt` -- the working set of public-API additions since the last release.

Workflow for changes that add or remove public API:

1. Make the source change. The build will fail with `RS0016` (declared API not in shipped or unshipped) or `RS0017` (shipped API removed from source).
2. Apply the analyzer code-fix in your IDE or run `dotnet format analyzers <csproj> --diagnostics RS0016 --severity info` from the repository root to populate `PublicAPI.Unshipped.txt` automatically.
3. Removals require an explicit `*REMOVED*` line in `PublicAPI.Unshipped.txt` plus removal of the symbol from `PublicAPI.Shipped.txt`. The diff makes the SemVer-breaking nature of the change visible in PR review.
4. Prerelease tags leave additions in `Unshipped.txt`. Before each stable
   release, move the accumulated contents of `Unshipped.txt` to `Shipped.txt`
   and reset the unshipped file to `#nullable enable` in the reviewed
   release-preparation commit. The signed tag then points to that already
   qualified commit.

`RS0026` ("Do not add multiple overloads with optional parameters") fires on the `UseMySql`, `UseHiLo`, and `IsInvisible` extension overloads because each carries an optional default (`mySqlOptionsAction = null`, `name = null`, `invisible = true`). The optional pattern is the EF Core community standard and part of the documented public surface. The suppression is scoped per-method via `[SuppressMessage("ApiDesign", "RS0026:Do not add multiple overloads with optional parameters", Justification = "...")]` on each affected declaration; the project-wide `TreatWarningsAsErrors=true` still applies so any **new** overload that introduces the same pattern fails the build until the author adds the explicit `SuppressMessage` attribute. The added optional parameter is still a SemVer break and demands reviewer attention.

`dotnet pack` validates all three packages against the last stable version of
the release line, which `PackageValidationBaselineVersion` in
`src/Directory.Build.props` names. After each stable publication, update that
version in a separate reviewed change. See ADR D-008 for the activation contract.

**Migration-operation handler changes.**

Changes to the public migration-operation handler SPI must preserve the exact
ownership and fail-closed contract in ADR D-027. In addition to the normal
public-API workflow:

1. Keep handler registration scoped and additive through a package-owned
   `IDbContextOptionsExtension.ApplyServices` implementation and
   `TryAddEnumerable`. Do not assume an application service registration enters
   EF Core's internal service provider.
2. Add a concrete custom `MigrationOperation` type for each independent intent.
   Do not claim a built-in EF Core operation or use a catch-all base type.
3. Exercise both registration orders, multiple independent extensions, exact
   dispatch, duplicate ownership, missing ownership, and every relevant
   `MigrationsSqlGenerationOptions` combination.
4. Preserve command order, command boundaries, and
   `TransactionSuppressed`. Validate the complete staged result before any
   outer builder mutation. A commandless result must use `Consumed(...)` and
   must prove that neighboring generated commands remain unchanged in every
   supported generation mode; an empty `Generated(...)` result remains invalid.
5. Route every engine difference through `MySqlMigrationFeatureSet` and the
   canonical internal capability chain. Do not add package-local version
   comparisons.
6. Prove that logs, activities, metrics, and provider-created exception text
   contain no SQL, connection string, object name, payload, or plugin exception
   message.
7. Add live integration coverage only for behavior that reaches an engine.
   Pure registration and in-memory SQL-generation contracts belong in unit,
   functional, packed-consumer, and benchmark verification. Keep the
   migration-workflow fixture wired through design-time normal and idempotent
   scripts, runtime migration, and the release bundle so every EF tooling path
   resolves the same options-owned handler graph.
8. Update the feature guide, diagnostic catalog, machine-readable
   observability contract, changelog, public API files, and ADR when their
   corresponding contracts change.

The complete package-author contract and verification matrix are documented in
[the handler guide](docs/guides/migration-operation-handlers.md).
