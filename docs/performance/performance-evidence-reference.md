# Performance evidence reference

This document records measurements of provider benchmarks with the hosts,
versions and methods they were taken with. BenchmarkDotNet produces the raw
measurements; [Benchmarks](../../benchmarks/README.md) describes how to run
them. No value below is a threshold, a guarantee or a release condition. The
earlier benchmark gate with its checked-in ceilings is retired; where a section
mentions a ceiling, it describes how that former limit was derived.

The integration scaffolding scale tests keep their own
[resource policy](../../tests/Doka.EntityFrameworkCore.MySql.Integration.Tests/Scaffolding/scaffolding-performance-policy.json): the
128-table, least-privilege scenario records duration as a diagnostic without a
runtime ceiling and enforces allocation, managed-heap growth and
metadata-command budgets; output determinism, visibility and cleanup checks
remain active.

## Evaluation policy

Benchmark results are engineering information. No measured time, ratio,
allocation or collection count rejects a build, a test run, a workflow or a
release, locally or on a hosted runner.

## Profiles

| Profile | Provider workloads |
| --- | --- |
| `smoke` | Workloads marked for the smoke profile |
| `scorecard` | Complete workload catalog |
| `stress` | Complete workload catalog with the largest parameter sets |

All provider workload measurements use the repository-owned BenchmarkDotNet
job. BenchmarkDotNet owns warmup, iterations, statistical summaries, and
memory diagnostics.

## Parameterized-collection ratio calibration

`ParameterizedCollectionBenchmark` measures indexed membership over 14,000
rows with a 10,000-value GUID collection. It runs explicit `EF.Parameter(...)`
(JSON), `EF.MultipleParameters(...)`, and `EF.Constant(...)` for both `Binary16`
and `Char36`. Setup and corpus creation occur outside the measured methods.

The ratios compare methods from the same BenchmarkDotNet run. No absolute
elapsed-time value is recorded for these comparisons, because host CPU capacity
is not portable.

Each ratio below divides the explicit JSON method by the named baseline.

The measurement on 2026-09-22 covered all six engine lines with their
digest-pinned images, .NET 10.0.12, SDK 10.0.401, and BenchmarkDotNet
0.15.8 on Apple M2 Max Arm64. Each target used one launch, one warmup, and three
measurement iterations per method.

| Target | B16 JSON/multi time | B16 JSON/multi alloc | B16 JSON/constant alloc | Char36 JSON/multi time | Char36 JSON/multi alloc | Char36 JSON/constant time | Char36 JSON/constant alloc |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| MySQL 8.4 | 0.576 | 0.174 | 0.491 | 0.482 | 0.240 | 0.592 | 0.738 |
| MySQL 9.7 | 0.549 | 0.174 | 0.491 | 0.482 | 0.242 | 0.585 | 0.738 |
| MariaDB 10.11 | 0.619 | 0.153 | 0.449 | 0.221 | 0.224 | 0.269 | 0.719 |
| MariaDB 11.4 | 0.619 | 0.174 | 0.491 | 0.199 | 0.242 | 0.231 | 0.738 |
| MariaDB 11.8 | 0.611 | 0.174 | 0.491 | 0.244 | 0.242 | 0.244 | 0.714 |
| MariaDB 12.3 | 0.564 | 0.174 | 0.491 | 0.243 | 0.242 | 0.258 | 0.738 |

Ratios are rounded to three decimals for documentation.

### Selective membership check

The 10,000-value benchmark does not establish the right default for small
collections. A separate 2026-09-22 diagnostic used 1,000,000 rows with unique
indexes on both GUID columns and 1, 5, 50, or 500 matching keys. The same
`CountAsync` LINQ predicate was executed with the explicit `EF.Parameter(...)`
JSON strategy and with `EF.MultipleParameters(...)` for `Binary16` and `Char36`.
Each case had five warmup calls followed by five batches of twenty calls. The
table reports the range of the median batch-time ratios from two repeated runs
on the populated table, with JSON time divided by multiple-parameter time.
Values above 1 mean that JSON was slower. The isolated, digest-pinned MySQL 8.4
and MariaDB 11.8 containers ran on the Apple M2 Max Arm64 host.

| Target and GUID format | 1 key | 5 keys | 50 keys | 500 keys |
| --- | ---: | ---: | ---: | ---: |
| MySQL 8.4 `Binary16` | 0.98-1.04 | 1.00-1.10 | 0.74-0.75 | 0.40-0.44 |
| MySQL 8.4 `Char36` | 0.95-1.04 | 0.89-1.06 | 0.85-0.90 | 0.54-0.55 |
| MariaDB 11.8 `Binary16` | 0.89-0.97 | 0.90-1.07 | 0.70-0.89 | 0.33-0.35 |
| MariaDB 11.8 `Char36` | 0.96-1.14 | 1.00-1.02 | 0.88-0.91 | 0.51-0.63 |

`EXPLAIN` of the executed SQL at 1 and 500 keys showed indexed lookups for
both formats and both modes. The JSON form read `JSON_TABLE` first and joined
to the entity column through its unique index with `eq_ref`; the multiple
parameter form used `const` at one key and indexed `range` at 500 keys.
Neither engine used a full entity-table scan in these cases. The initial
MySQL `Binary16` 50-key batch immediately after seeding was noisy (JSON
median 3.674 ms versus 1.518 ms); subsequent runs on the same populated
table gave 0.983 versus 1.317 ms and 0.913 versus 1.230 ms. The table uses
those repeated runs and makes no claim that small collections always favor
JSON. At one to five keys, observed differences were small and changed sign
between runs.

This was a targeted diagnostic, not BenchmarkDotNet evidence. It confirms that the observed large-collection gain does not require a
table scan for the tested selective shapes. It did not cover relationship
includes or split queries; a selective relationship query timed out under the
JSON default in 10.4.3. No incorrect results were reported. Query plans and
latency can change with other predicates, data distributions, engine versions,
and hosts. EF Core's [collection translation guidance][ef-collections] also
calls out this workload dependence. Keep the per-query mode override for
measured exceptions; do not infer a universal optimal mode from these ratios.

## Sliding-cache ratio calibration

The sliding-cache ratio divides the mean of
`ParallelSlidingBufferReadsAsync` by the same-run mean of
`ParallelBufferReadsAsync`. Both methods read one 1 KiB value with sixteen
parallel readers. It compares end-to-end refresh overhead, including database
transactions and round trips, not isolated lock duration; both paths slowing
together can leave the ratio unchanged. The ratios were measured on 2026-08-26
in eighteen independent BenchmarkDotNet runs: three per target, with both
methods in each run. Each run used one launch, three warmups, and seven
requested measurement iterations per method. BenchmarkDotNet's normal outlier
handling determines the retained `OriginalValues` count.

The host was an Apple M2 Max running macOS Tahoe 26.5.2, Arm64, .NET 10.0.11
(SDK 10.0.400), and BenchmarkDotNet 0.15.8, in Release without an attached
debugger. No builds or tests ran concurrently with calibration. Containers
used the exact digest-pinned images of 2026-08-26;
each retained run's `image.json` records its full immutable image reference.
The image tags below identify those pins, not mutable-tag-only evidence.

| Target | Image tag | Minimum ratio | Maximum ratio | Former ceiling |
| --- | --- | ---: | ---: | ---: |
| `mysql84` | `mysql:8.4.11` | 11.701880 | 12.884331 | 17 |
| `mysql97` | `mysql:9.7.2` | 11.927741 | 14.481168 | 19 |
| `mariadb1011` | `mariadb:10.11.18` | 5.723713 | 8.628951 | 11 |
| `mariadb114` | `mariadb:11.4.12` | 6.649563 | 7.054340 | 9 |
| `mariadb118` | `mariadb:11.8.8` | 7.346698 | 8.135599 | 11 |
| `mariadb123` | `mariadb:12.3.2` | 5.825890 | 6.510264 | 9 |

Each former ceiling was `ceil(1.25 * maxRatio)`, using the unrounded maximum of
the three measured ratios for that target. The displayed ratios are rounded to
six decimal places. The ratio is not hardware independent; these are local
Arm64 runs.

The original evidence was written to
`artifacts/benchmarks/cache-followup-20260826/<target>/run-<1..3>/`, which is
not under version control.
Each directory contains `image.json`, `benchmark.log`, and the full
BenchmarkDotNet JSON under `reports/results/`. The measured benchmark source
SHA-256 was
`f0322a027b5b701254e3220c23de97657017e4808a058f49a4687a9a9cf647f8`;
the refresh source SHA-256, including its comment correction, was
`c842f600e998affd757ad087c6e3c674cc0435bd3bd2fa05a4ca97485040f508`.

To repeat a run, use a healthy isolated container with its recorded image pin
and resolve its dynamic port, then run both methods into a fresh directory:

```sh
DOKA_BENCHMARK_TARGET=<target> \
DOKA_BENCHMARK_DATABASE_PORT=<isolated-port> \
DOKA_BENCHMARK_PROFILE=smoke \
dotnet \
  artifacts/bin/Doka.EntityFrameworkCore.MySql.Benchmarks/release/Doka.EntityFrameworkCore.MySql.Benchmarks.dll \
  --filter '*DistributedCacheBenchmark.ParallelBufferReadsAsync' \
           '*DistributedCacheBenchmark.ParallelSlidingBufferReadsAsync' \
  --iterationCount 7 --artifacts <fresh-directory>
```

## Generic LIKE measurement boundaries

`GenericLikeBenchmark` has exactly two measured paths over the same numeric,
`DateTime`, and GUID predicate:

| Method | Measured work | Excluded setup |
| --- | --- | --- |
| `CachedScalarQueryToQueryString` | Expression construction, parameter extraction, warmed query-cache lookup, and debug SQL preparation | Context, model, service initialization, and first compilation |
| `CompileScalarQueryToQueryString` | Expression construction, parameter extraction, cache-miss processing, query compilation, and debug SQL preparation | Context, model, and service initialization |

Both contexts are initialized and both methods are called in `GlobalSetup`.
The compilation context uses the same prebuilt model and a benchmark-local
non-caching `IMemoryCache`, following the
[EF Core 10.0.8 compilation benchmark][ef-compilation-benchmark]. The cache
instance is reused; it never stores compiled queries and never evicts entries
from the normal context's cache. EF services and contexts are not recreated
inside either measured method. These methods only generate SQL; neither
opens a database connection or measures database execution.

Compilation includes EF preprocessing, SQL translation, shaper and delegate
compilation, and `ToQueryString` preparation. It is not an isolated measurement
of the LIKE translator. The non-caching entry bookkeeping is also part of the
measured cache-miss path. The warmed path does not claim to compile a query
again: EF's [query compiler][ef-query-compiler] reuses the cached delegate.

The previous `CompileScalarQuery` measurement disabled service-provider
caching. Its allocation budget included context/service construction despite
sharing a model; it cannot be compared directly with the corrected boundary
as a provider performance improvement. The former `TranslateScalarCorpus`
name also overstated what the warmed path measured.

Behavioral tests observe EF compilation events: each uncached call compiles
once, cached calls do not compile, both return the same complete SQL, and
context/model/service identities remain stable.

### LIKE allocation measurements

On 2026-08-26, three independently started runs per engine family measured
both corrected methods. Each run used one launch, three warmups, and seven
requested iterations. No builds or tests ran concurrently. The host was the same Apple M2 Max/macOS 26.5.2 Arm64
environment described above, using SDK 10.0.400, runtime 10.0.11,
BenchmarkDotNet 0.15.8, and resolved EF Core 10.0.8.

| Target profile | Cached path bytes, min-max | Compiling path bytes, min-max |
| --- | ---: | ---: |
| `mysql84` | 18,257-18,385 | 201,182-202,641 |
| `mariadb114` | 18,257-18,337 | 202,600-204,180 |

The raw reports and logs were written to
`artifacts/benchmarks/like-measurement-20260826/<target>/run-<1..3>/`, which is
not under version control. The measured `GenericLikeBenchmark.cs` SHA-256 is
`c3c16a6fd7b25300ca6609f4e14ee75553cc06b52ac2753c0410e7e2ca9fd8f8`.
Run the Release benchmark assembly with `--filter '*GenericLikeBenchmark*'`
and `--iterationCount 7`, setting `DOKA_BENCHMARK_TARGET` to each profile and
using a fresh `--artifacts` directory for every run. These are SQL-generation
profiles, not a claim of database execution or six-engine live validation.

## Primary sources

- [BenchmarkDotNet documentation](https://benchmarkdotnet.org/articles/overview.html)
- [BenchmarkDotNet memory diagnostics](https://benchmarkdotnet.org/articles/configs/diagnosers.html)

[ef-compilation-benchmark]: https://github.com/dotnet/efcore/blob/v10.0.8/benchmark/EFCore.Benchmarks/Query/QueryCompilationTests.cs
[ef-query-compiler]: https://github.com/dotnet/efcore/blob/v10.0.8/src/EFCore/Query/Internal/QueryCompiler.cs
[ef-collections]: https://learn.microsoft.com/ef/core/what-is-new/ef-core-10.0/breaking-changes#parameterized-collections-now-use-multiple-parameters-by-default
