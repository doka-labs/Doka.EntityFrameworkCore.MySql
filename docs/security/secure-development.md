# Secure development

## Review the boundary that changed

A pull request that changes a trust boundary of the
[security design](security-design.md#trust-boundaries) updates the threats,
controls and assurance cases there and the invariants in
[SECURITY.md](../../SECURITY.md) in the same pull request; the review checks
that the controls still hold. Every pull request needs one approval and
resolved review threads under the ruleset `main` before it can be merged.

## Developer knowledge

The [contributing guide](../../CONTRIBUTING.md) lists the product rules, the
[architecture decisions](../decisions/README.md) record the reasons behind
each contract, and the security design names the threats a change must keep
in mind.

## Input validation

| Untrusted input | Where it is checked | Evidence |
| --- | --- | --- |
| Query and entity values | never interpreted: they stay parameters or pass the literal encoder of their type mapping | [query translation tests](../../tests/Doka.EntityFrameworkCore.MySql.Functional.Tests/Query/MySqlQueryTranslationCoverageTests.cs) |
| Charset, collation and storage engine names | one validator that accepts a bounded ASCII vocabulary and rejects everything else before SQL is emitted | [SQL token tests](../../tests/Doka.EntityFrameworkCore.MySql.Tests/Storage/MySqlSqlTokenValidatorTests.cs) |
| Identifiers, JSON paths and SQL literals | the encoder of their syntax; an identifier is delimited and escaped, not filtered | [defensive validation tests](../../tests/Doka.EntityFrameworkCore.MySql.Functional.Tests/Infrastructure/MySqlDefensiveValidationTests.cs) |
| Spatial WKT and WKB from the database | an iterative guard that rejects more than 256 structural parser frames before the recursive parser runs | [spatial input tests](../../tests/Doka.EntityFrameworkCore.MySql.Tests/Spatial/MySqlSpatialInputGuardTests.cs) |
| Database metadata during reverse engineering | bounded parsing; names and literals reach generated C# only through the identifier and literal services of EF Core | [database model factory tests](../../tests/Doka.EntityFrameworkCore.MySql.Tests/Scaffolding/MySqlDatabaseModelFactoryTests.cs) |
| Cache keys and values | invalid keys and arguments are rejected at the public entry points before any network access | [cache input tests](../../tests/Doka.EntityFrameworkCore.MySql.Tests/Caching/MySqlCacheInputTests.cs) |
| Connection strings and provider options | validated when the options are built; invalid combinations throw before a connection opens | [provider configuration](../guides/provider-configuration.md) |

Each check accepts what is valid and rejects the rest; none is a list of
forbidden values. SQL that the application passes to a raw SQL API is not
input of the provider and is not checked.

## Hardening

| Mechanism | Where it is turned on |
| --- | --- |
| Nullable reference types, analyzers at `latest-Recommended` and warnings as errors | `Directory.Build.props` |
| Trim and AOT analyzers on the three packages | `IsTrimmable`, `EnableTrimAnalyzer` and `EnableAotAnalyzer` in each project under `src/` |
| No `unsafe` code in the packages | no project sets `AllowUnsafeBlocks` |
| Unsupported query translations fail | they do not fall back to client evaluation; see [Limitations](../limitations.md) |
| Unsupported server versions are rejected by default | `MySqlServerVersionCompatibilityMode`; see [Support and qualification](../support-and-qualification.md#platform-matrix) |
| Fixed bounds of process-wide caches and of spatial parsing depth | [Secure deployment requirements](security-design.md#secure-deployment-requirements) |
| Telemetry without payloads | [`observability-contract.json`](../../tests/Doka.EntityFrameworkCore.MySql.Tests/Diagnostics/observability-contract.json), bound by tests |

## Static analysis and dependency review

| Check | Where it runs | What it blocks |
| --- | --- | --- |
| .NET analyzers at `latest-Recommended` with warnings as errors, code style in the build, and the public API files (`Directory.Build.props`) | every build, locally and in CI | a build with an analyzer warning or an undeclared public API change |
| Code style (`code-style.yml`) | `.github/workflows/ci.yml` | the required check `required / Required` |
| CodeQL default setup for C#, GitHub Actions and Python | GitHub code scanning on pull requests and weekly | a merge with an error or a high or critical security alert (ruleset `main`) |
| Workflow lint: actionlint, zizmor and shellcheck (`workflow-lint.yml`) | `.github/workflows/ci.yml` | the required check `required / Required` |
| Dependency review (`dependency-review.yml`) | `.github/workflows/dependency-review.yml` on pull requests | the required check `dependency-review / Review` for a vulnerable or disallowed dependency |
| NuGet audit of every project for direct and transitive advisories of every severity (`dependency-audit.yml`) | every night on `main`, on other active lines through `release-lines.yml` | nothing in regular builds, which show an advisory as a warning; the audit run fails and shows the advisory |
| Restore of the lowest and the newest admitted MySqlConnector 2.x and 3.x versions (`tests-engine.yml`) | `.github/workflows/ci.yml` and every week through `.github/workflows/maintenance.yml` | the required check `required / Required` when an admitted driver version no longer restores or passes the driver contract |
| Dependabot updates for NuGet, the .NET SDK, GitHub Actions and the database images | `.github/dependabot.yml` | nothing; each update runs the CI of its line |
| Actions pinned by full commit SHA | the Actions policy of the repository | a workflow that uses an action by tag |

The audit covers known NuGet advisories for the dependency graphs of the
projects. It does not find unknown vulnerabilities, and it does not cover
the installed SDK and runtime, the implementations of GitHub Actions or the
operating system of the database images; those follow the advisories of
their vendors and the Dependabot updates. Every active release line is
audited on its own, because Dependabot opens security updates only for the
default branch: an older line can be affected while `main` is clean. The
Dependabot rule that keeps MySqlConnector at its lowest admitted version
also hides security updates within 3.x, so the weekly restore of the newest
2.x and 3.x versions is what reports an advisory there.

MySqlConnector 2.6.1 is the security floor: releases from 10.6.3 require it
because of
[GHSA-473q-m89c-ghf8](https://github.com/advisories/GHSA-473q-m89c-ghf8),
which lets an intercepting attacker read the password with `VerifyCA` or
`VerifyFull`, no `SslCa` and a nonempty password. From 10.6.7 the range also
admits 3.x; this does not permit a driver below 2.6.1.

For each finding of an audit:

1. Identify the affected line, the exact package and version, the advisory
   and the direct or transitive dependency path in the report of that line.
2. Distinguish a real advisory from unavailable data or an incomplete
   restore; a result counts as clean only when the advisory source was
   reachable.
3. Review a compatible update or a higher package floor on every affected
   line. A clean `main` does not clear an older line, and a finding in one
   line does not prove that all are affected.
4. Link the pull requests of the lines and record where a fix does not
   apply. Do not silence the audit, add a blanket suppression or merge a
   platform upgrade only to make a maintenance line pass.
5. Run the audit of the line and its tests again. A passing audit alone is no
   evidence of compatibility.

A failed audit is visible in GitHub Actions; it opens no issue and no pull
request.

## Dynamic analysis evidence

The specification tests run the relational specification suites of EF Core
against real servers of every engine line in containers, and the integration
tests run the provider, the spatial extension and the cache against the same
servers. Reverse engineering is tested with hostile names, comments and
defaults, SQL generation with hostile tokens, literals and paths, and spatial
input with nested and oversized values. The engine contracts publish a
trimmed application and deploy a migration bundle against a server. The
[test ownership](../support-and-qualification.md#test-ownership) lists the
projects. No fuzzing runs.

## Cryptographic boundary

The packages encrypt and decrypt nothing and handle no passwords or keys
beyond passing the connection string to MySqlConnector, which owns TLS and
authentication. The provider uses SHA-256 from the base class library to
derive opaque scope identifiers for telemetry, and the cache uses
`RandomNumberGenerator` for the revision of a cache entry, which lets a
sliding refresh detect that the entry was replaced; neither protects secrets.
`XxHash64` of `System.IO.Hashing` derives stable suffixes of temporal names
and is not a cryptographic hash. Signing of tags, packages and attestations
happens in the release workflows, not in the libraries.

## Reports, advisories, and credentials

- Vulnerabilities are reported privately as the
  [security policy](../../SECURITY.md) describes; private vulnerability
  reporting is enabled for the repository.
- A finding of the dependency audit is handled in this order: identify the
  affected release line, the package version, the advisory and the direct or
  transitive path in the report of that line; separate a real advisory from
  unavailable advisory data or an incomplete restore, which is never a clean
  result; review a compatible update or a higher lower bound on every
  maintained line; do not suppress the audit or move a maintenance line to
  another platform major to remove the finding; run the audit and the tests
  of each changed line again.
- Secret scanning with push protection is enabled for the repository.
- The repository holds no credentials of a real system. The database
  services of `docker/compose.yml` use known test passwords and listen on
  the IPv4 loopback address only. The release obtains a short-lived nuget.org
  API key through Trusted Publishing in the publish job; the only stored
  secret is the nuget.org user name `NUGET_USER` of the `nuget` environment.

## Primary sources

- [GitHub: About code scanning with CodeQL](https://docs.github.com/en/code-security/code-scanning/introduction-to-code-scanning/about-code-scanning-with-codeql)
- [GitHub: About dependency review](https://docs.github.com/en/code-security/supply-chain-security/understanding-your-software-supply-chain/about-dependency-review)
- [NuGet: Auditing package dependencies](https://learn.microsoft.com/nuget/concepts/auditing-packages)
- [GitHub: About secret scanning](https://docs.github.com/en/code-security/secret-scanning/introduction/about-secret-scanning)
- [NuGet: Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing)
