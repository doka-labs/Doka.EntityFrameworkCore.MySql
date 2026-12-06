# Support and qualification

## Product baseline

| Package | Target framework | Direct dependencies |
| --- | --- | --- |
| `Doka.EntityFrameworkCore.MySql` | `net10.0` | `Microsoft.EntityFrameworkCore.Relational` `[10.0.8, 10.1.0)`, `MySqlConnector` `[2.6.1, 4.0.0)`, `System.IO.Hashing` `10.0.15` |
| `Doka.EntityFrameworkCore.MySql.NetTopologySuite` | `net10.0` | `Doka.EntityFrameworkCore.MySql` of the same version, `NetTopologySuite` `2.6.0` |
| `Doka.Caching.MySql` | `net10.0` | `MySqlConnector` `[2.6.1, 4.0.0)`, `Microsoft.Extensions.Caching.Abstractions`, `Microsoft.Extensions.DependencyInjection.Abstractions`, `Microsoft.Extensions.Logging.Abstractions` and `Microsoft.Extensions.Options` `10.0.15` |

The ranges are set in `Directory.Packages.props`; MySqlConnector 2.6.1 is the
lowest version without
[GHSA-473q-m89c-ghf8](https://github.com/advisories/GHSA-473q-m89c-ghf8).

## Framework release lines

| Line | Branch | Framework | Versions | Status |
| --- | --- | --- | --- | --- |
| 11 | `main` | .NET 11, EF Core 11 | `11.x` | active |
| 10 | `maintenance/10.x` | .NET 10, EF Core 10 | `10.x` | active |

`.github/release-policy.json` on `main` is the source of the lines.

## Platform matrix

| Component | Supported | Tested in CI |
| --- | --- | --- |
| MySQL | 8.4 LTS, 9.7 LTS | 8.4.13, 9.7.4 |
| MariaDB | 10.11 LTS, 11.4 LTS, 11.8 LTS, 12.3 LTS | 10.11.20, 11.4.14, 11.8.10, 12.3.4 |
| EF Core | 10.0.x | 10.0.8 and the newest 10.0 patch the specification baseline records; every week the newest published patch |
| MySqlConnector | 2.x from 2.6.1, 3.x | 2.6.1, the newest 2.x and the newest 3.x |
| Operating system of the tests | not restricted by the packages | Ubuntu 26.04 on x64 runners |

Support belongs to the release line of an engine; the tests run against the
exact image that `docker/compose.yml` pins. A server version outside the
matrix is rejected by the provider configuration unless the application
selects `MySqlServerVersionCompatibilityMode.AllowUnsupported`, which carries
no support and emits `MySqlEventId.UnsupportedServerVersion`.
[Limitations](limitations.md) lists what the matrix excludes.

`MySqlConnector` is the only supported ADO.NET driver.

The provider supports every actively maintained MySQL and MariaDB LTS line. A
patch pin moves only after the full run of
[Local verification levels](#local-verification-levels) has passed against
the replacement image.

| Engine | Supported line | Qualified patch | GA | Vendor maintenance or support horizon | Test target |
| --- | --- | --- | --- | --- | --- |
| MySQL | 8.4 LTS | 8.4.13 | 2024-04-30 | Extended Support through Apr 2032 | `mysql84` |
| MySQL | 9.7 LTS | 9.7.4 | 2026-04-21 | 5 years Premier plus 3 years Extended; exact chart row pending | `mysql97` |
| MariaDB | 10.11 LTS | 10.11.20 | 2023-02-16 | Community maintenance through 2028-02-16 | `mariadb1011` |
| MariaDB | 11.4 LTS | 11.4.14 | 2024-05-29 | Community maintenance through 2029-05-29 | `mariadb114` |
| MariaDB | 11.8 LTS | 11.8.10 | 2025-06-04 | Community maintenance through 2028-06-04 | `mariadb118` |
| MariaDB | 12.3 LTS | 12.3.4 | 2026-05-29 | TBC by the MariaDB Foundation | `mariadb123` |

Oracle documents 8.4 and 9.7 as consecutive MySQL LTS series. The MariaDB
Foundation identifies 10.11, 11.4, 11.8, and 12.3 as LTS series; 12.3.2 is the
first 12.3 GA release. The horizon column preserves the vendors' distinct
terminology. Oracle's published chart gives month-level Premier and Extended
Support dates for 8.4; its LTS policy gives the same five-plus-three-year term
for 9.7, but the chart has not yet published a 9.7 row. MariaDB publishes
Community maintenance dates and still marks the 12.3 horizon as TBC.

MySQL 8.0 and MariaDB 10.6 are legacy compatibility lines. They are not part
of the support matrix even when a vendor offers a separate commercial or
extended-support arrangement. Other innovation, short-term, preview, RC, and
future lines remain unvalidated.

Managed services are supported only when they expose a verified database line
and do not introduce service-specific behavioral differences. Azure Database
for MySQL and Amazon Aurora MySQL are not inferred to be compatible from
their version strings; they remain outside this matrix until tests of this
repository run against them.

The lifecycle sources were retrieved on 2026-08-11; the image tags and
digests were read from the registry on 2026-12-05:

- [MySQL release model and LTS policy](https://dev.mysql.com/doc/refman/9.7/en/mysql-releases.html)
- [MySQL 8.4.0 GA release notes](https://dev.mysql.com/doc/relnotes/mysql/8.4/en/news-8-4-0.html)
- [MySQL 8.4 LTS downloads](https://dev.mysql.com/downloads/mysql/8.4.html)
- [MySQL 9.7.0 GA release notes](https://dev.mysql.com/doc/relnotes/mysql/9.7/en/news-9-7-0.html)
- [MySQL 9.7 LTS downloads](https://dev.mysql.com/downloads/mysql/9.7.html)
- [Oracle Lifetime Support Policy for Technology Products](https://www.oracle.com/us/support/library/lifetime-support-technology-069183.pdf)
- [Official MySQL image catalog](https://github.com/docker-library/official-images/blob/master/library/mysql)
- [Official MariaDB image catalog](https://github.com/docker-library/official-images/blob/master/library/mariadb)
- [MariaDB Server maintenance policy](https://mariadb.org/about/)
- [MariaDB Server release history](https://mariadb.org/mariadb/all-releases/)
- [MariaDB 12.3 LTS announcement](https://mariadb.org/mariadb-server-12-3-lts-released/)

The supported lines differ in what the engine provides and what the provider
emulates:

| Engine | Supported line | JSON storage | Sequences | `RETURNING` | Temporal tables |
| --- | --- | --- | --- | --- | --- |
| MySQL | 8.4 LTS | native | emulated | unavailable in the engine | provider emulation |
| MySQL | 9.7 LTS | native | emulated | unavailable in the engine | provider emulation |
| MariaDB | 10.11 LTS | validated alias | native | native | native |
| MariaDB | 11.4 LTS | validated alias | native | native | native |
| MariaDB | 11.8 LTS | validated alias | native | native | native |
| MariaDB | 12.3 LTS | validated alias | native | native | native |

All six lines provide native CTE support. Runtime capability diagnostics
classify provider behavior as `Native`, `Emulated`, or `UnsupportedByEngine`.

## Maintenance

| Line | Receives | Until |
| --- | --- | --- |
| 11 | features, correctness fixes and security fixes | 2028-11-14, the end of support of .NET 11 |
| 10 | correctness fixes, security fixes and compatible dependency updates | 2028-11-14, the end of support of .NET 10 |

The dates follow the
[.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core).
A fix reaches a line through its own pull request and is tested against the
dependencies of that line; a maintenance line does not move to another major
version of the SDK or of EF Core. Support is given without a response time.

## Test ownership

| Area | Test project | Runs in |
| --- | --- | --- |
| Type mapping, SQL generation helpers, options, diagnostics, resilience, scaffolding model, cache logic, repository tooling | `tests/Doka.EntityFrameworkCore.MySql.Tests` | `tests-repository.yml` |
| Query translation, migrations SQL, model building and design-time services without a server | `tests/Doka.EntityFrameworkCore.MySql.Functional.Tests` | `tests-repository.yml` |
| Relational specification suites of EF Core against a server | `tests/Doka.EntityFrameworkCore.MySql.Functional.Tests`, tests of the `Specification` namespace and of the categories `Spec` and `Live` | `tests-specification.yml`, once per engine line |
| Provider, spatial extension and cache against a server; scaffolding round trips; pool and failover behavior | `tests/Doka.EntityFrameworkCore.MySql.Integration.Tests` | `tests-integration.yml`, on every engine line |
| Samples | `samples/` through `SampleExecutionTests` of the integration tests | `tests-integration.yml`, on every engine line |
| Migration deployment through the application, the EF Core tools, SQL scripts and a bundle | `MigrationDeploymentTests` of the integration tests | `tests-integration.yml`, on every engine line |
| Trimmed and NativeAOT applications | `RuntimePostureTests` of the integration tests, with the applications under `eng/runtime-smoke/` | `tests-integration.yml`, on MySQL 8.4 |
| EF Core range, MySqlConnector range | scripts under `eng/testing/` | `tests-engine.yml` |

## Required behavioral coverage

The tests must cover, on every engine line: query translation with its
parameterization, change tracking and update commands, migrations and their
lock, reverse engineering, type mappings including GUID formats, JSON and
spatial types, temporal tables and common table expressions, retries and
cancellation, telemetry fields, and the expiration, cleanup and cancellation
of the cache.

`.github/coverage-policy.json` sets these thresholds for the merged reports of
all test jobs of a run:

| Assembly | Lines | Branches |
| --- | --- | --- |
| `Doka.Caching.MySql` | 96 % | 92 % |
| `Doka.EntityFrameworkCore.MySql` | 91 % | 79 % |
| `Doka.EntityFrameworkCore.MySql.NetTopologySuite` | 90 % | 77 % |

It also sets thresholds for 20 classes whose defects would change SQL or
data silently.

## Performance evidence

`benchmarks/` measures query, update, migration, scaffolding and cache
workloads with BenchmarkDotNet against a database server. The measurements
are evidence for a change, run on demand, and are not a gate: no build fails
because of a timing or an allocation value.
[Performance evidence](performance/performance-evidence.md) describes how to
run and read them.

## Local verification levels

| Level | Command | Covers |
| --- | --- | --- |
| Repository tests | `./eng/testing/test.sh` | unit and functional tests without a server, the specification contract and discovery |
| One engine line | `./eng/testing/test-spec-target.sh mysql84 artifacts/spec-tests/mysql84` and `./eng/testing/test-integration.sh mysql84 artifacts/integration/mysql84` | specification and integration tests of one line |
| Full run | `./eng/testing/test-spec-target.sh` and `./eng/testing/test-integration.sh` for each of the six targets | everything the CI runs except the two dependency ranges |

## Evidence boundaries

- The tests prove the behavior on the pinned images, not on other patches,
  forks, managed services or operating systems.
- A managed service such as Azure Database for MySQL or Amazon Aurora MySQL
  is not covered by its version string; no test runs against one.
- The specification suites prove the cases EF Core ships; the
  [limitations](limitations.md) list the cases that are excluded with their
  reason.
- Coverage proves that code ran in a test, not that its result was checked.
- Benchmarks prove a measurement on one machine, not a guarantee.

## Adding or updating support

1. Record the decision under `docs/decisions/` when an engine line, a
   framework line or a dependency range is added or removed.
2. For an engine line, add its service with image tag and index digest to
   `docker/compose.yml`, its target to the test scripts and workflows, and its
   capabilities to the engine profile; for a patch of an existing line,
   change tag and digest in `docker/compose.yml` only.
3. Run the full run of [Local verification levels](#local-verification-levels)
   and update the specification baseline for a new EF Core patch.
4. Update [Platform matrix](#platform-matrix), [Limitations](limitations.md)
   and the changelog in the same pull request.
