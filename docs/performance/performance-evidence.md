# Performance and memory evidence

Provider benchmarks are measured with BenchmarkDotNet and started explicitly.
No benchmark value or relative change is a test, build, CI or release
threshold, and no workflow runs them. The release candidate neither invokes
benchmarks nor consumes their results.

## Choose the right document

| Task | Canonical owner |
| --- | --- |
| Run a benchmark, select a target or a profile | [Benchmarks](../../benchmarks/README.md) |
| Read earlier measurements and their conditions | [Performance Evidence Reference](performance-evidence-reference.md) |
| Understand why paired comparisons were retired | [Paired Performance Methodology](paired-performance-methodology.md) |
| Benchmark tooling on .NET 11 and large cache-write samples | [Performance Baseline Operations](performance-baseline-operations.md) |
| Investigate enumeration costs with complete offline methods | [Enumeration Performance Measurements](enumeration-performance.md) |

## Query and direct-write feature diagnostics

The feature diagnostics introduced with 10.7.0 use the same benchmark
executable. This 11.0.0 / .NET 11 line pins BenchmarkDotNet `0.16.0-preview.2`
in `Directory.Packages.props`; the .NET 10 line uses `0.15.8`. The temporary
preview is benchmark/test-only, as described in the
[runner compatibility policy](performance-baseline-operations.md#net-11-benchmark-tooling).
Historical .NET 10 measurements retain their original runtime and tool identities.

Select these families explicitly when investigating the features:

| Family | Measured work and setup controls |
| --- | --- |
| `QueryEnumerationBenchmark`, `compile-cte-*` | Complete uncached EF compilation for three references, six dependent definitions and a fifty-field model pruned to four shared columns. Setup verifies SQL shape and a closed connection. |
| `QueryEnumerationBenchmark`, `compile-recursive-numeric` | Complete bounded recursive compilation, including its depth control and ordered payload. |
| `QueryEnumerationBenchmark`, `compile-window-*` | Complete fluent-window, global indexed and grouped indexed compilation, with independent SQL-shape controls. |
| `DirectWriteBenchmark` | Complete public UPSERT/INSERT SELECT operations for 1 row/3 mapped columns and 14,000 rows/50 mapped columns. Setup verifies every native value, affected count, data-command count, batching and transaction behavior. |

Run a selected family from the Release benchmark output, for example:

```bash
dotnet artifacts/bin/Doka.EntityFrameworkCore.MySql.Benchmarks/release/Doka.EntityFrameworkCore.MySql.Benchmarks.dll \
  --filter '*QueryEnumerationBenchmark*' --artifacts <fresh-results-directory>
```

For `DirectWriteBenchmark`, first start a server of the target and set
`DOKA_BENCHMARK_TARGET` and `DOKA_BENCHMARK_DATABASE_PORT` to the target and its
mapped port. Select `--filter '*DirectWriteBenchmark*'`. The fixture creates
and removes only its uniquely named database. Inputs and schema setup stay
outside measurement; public binding, batching, native execution and cleanup
remain measured. INSERT SELECT uses server-side source rows. Target clearing
occurs outside each measured operation with one invocation per iteration.

Retain the exact runtime, engine, model width and complete raw reports when
comparing revisions. Timing and allocation observations from one host or patch
do not establish a general application speedup. SQL/value/control failures
remain failures regardless of timing.

## Prerequisites

- the repository-pinned .NET SDK; and
- Docker with Compose support for benchmarks that execute SQL.

## Run one target

Start the server of one target from its pinned image, run the selected
benchmarks and remove the server with its data:

```bash
docker compose -f docker/compose.yml up -d --wait mariadb118
DOKA_BENCHMARK_TARGET=mariadb118 \
DOKA_BENCHMARK_PROFILE=smoke \
dotnet run --project benchmarks/Doka.EntityFrameworkCore.MySql.Benchmarks -c Release -- \
  --filter '*ProviderWorkloadBenchmarks*' --artifacts <fresh-results-directory>
docker compose -f docker/compose.yml down --volumes
```

Record competing work on the host when interpreting time, throughput and
process-memory observations.

## Evidence locations

BenchmarkDotNet writes its logs and full JSON reports below the directory given
with `--artifacts`. Nothing else is derived from them.
