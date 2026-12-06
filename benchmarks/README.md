# Benchmarks

The executable `Doka.EntityFrameworkCore.MySql.Benchmarks` measures provider
paths with BenchmarkDotNet. It is started explicitly. No benchmark value or
relative change is a test, build, CI or release threshold.

## Run settings

Build in Release and select benchmarks with BenchmarkDotNet's own options:

```sh
dotnet build Doka.EntityFrameworkCore.MySql.slnx -c Release
dotnet run --project benchmarks/Doka.EntityFrameworkCore.MySql.Benchmarks -c Release --no-build -- --list flat
dotnet run --project benchmarks/Doka.EntityFrameworkCore.MySql.Benchmarks -c Release --no-build -- --filter '*GenericLikeBenchmark*' --artifacts <fresh-directory>
```

Every run adds the memory diagnoser and the full JSON exporter and stops at the
first failed benchmark. Three environment variables select the run:

| Variable | Default | Meaning |
| --- | --- | --- |
| `DOKA_BENCHMARK_TARGET` | `mysql84` | Engine line: `mysql84`, `mysql97`, `mariadb1011`, `mariadb114`, `mariadb118` or `mariadb123` |
| `DOKA_BENCHMARK_DATABASE_PORT` | the port `docker/compose.yml` publishes for the target | Port of the server on `127.0.0.1` |
| `DOKA_BENCHMARK_PROFILE` | `smoke` | `smoke`, `scorecard` or `stress` |

The profile selects breadth only. `smoke` runs the provider workloads marked
for it and the smallest parameter sets; `scorecard` and `stress` run every
provider workload and larger row counts.

## Feature families

| Family | Benchmark types |
| --- | --- |
| Provider workloads | `ProviderWorkloadBenchmarks` runs the named workloads of the model, query, JSON, spatial and write catalogs |
| Model and options | `ModelInitializationBenchmarks`, `OptionsBuildBenchmarks`, `TypeMappingBenchmark` |
| Query translation and compilation | `QueryTranslationBenchmarks`, `CompiledQueryBenchmarks`, `GenericLikeBenchmark`, `ParameterizedCollectionBenchmark`, `QueryEnumerationBenchmark`, `IdentifierQuotingBenchmark`, `TemporalLiteralBenchmark` |
| Query execution | `HotPathBenchmarks`, `GroupByBenchmarks`, `PaginationBenchmarks`, `ProjectionBenchmarks`, `TemporalProviderBenchmarks`, `StoredProcedureEnumerationBenchmark`, `EnumerationControlBenchmark` |
| JSON and spatial | `JsonBenchmarks`, `JsonComparerBenchmark`, `JsonElementMaterializationBenchmark`, `SpatialBenchmarks` |
| Writes | `SaveChangesBenchmarks`, `BulkInsertBenchmark`, `BulkInsertSqlGenerationBenchmark`, `DirectWriteBenchmark`, `WritePathEnumerationBenchmark`, `ParameterSizeInterceptorBenchmark` |
| Value generation | `HiLoBulkInsertBenchmarks`, `HiLoStateCacheBenchmarks` |
| Migrations | `MigrationsSqlGenerationBenchmarks`, `MigrationOperationHandlerDispatchBenchmark`, `MigrationOperationHandlerGenerationBenchmark` |
| Distributed cache | `DistributedCacheBenchmark` |

## Providers and resource ownership

Benchmarks that execute SQL need a running server of the selected target. Start
one from the pinned image and remove it with its data afterwards:

```sh
docker compose -f docker/compose.yml up -d --wait mysql84
docker compose -f docker/compose.yml down --volumes
```

The benchmarks connect as the root user of that Compose service. They create
and drop only databases they name themselves. Benchmarks that only generate SQL open
no connection.

## Measurement boundaries

- Setup, corpus creation and schema creation run outside the measured methods
  unless a benchmark names them as its subject.
- `GenericLikeBenchmark` measures expression construction, parameter extraction
  and debug SQL preparation, once with a warmed query cache and once with query
  compilation. Context, model and service initialization are excluded.
- The large cache writes of `DistributedCacheBenchmark` report a warm average
  over 128 awaited writes per measurement window. Shared pool capacity can grow
  when async continuations return buffers on different threads; those are real
  allocations and stay in the measurement, so single runs can differ by about
  the size of one payload.
- `ParameterizedCollectionBenchmark` compares the JSON, multiple-parameter and
  constant translations of one membership predicate inside the same run.

[Performance Evidence Reference](../docs/performance/performance-evidence-reference.md)
records earlier measurements of these families with their hosts and versions.

## Exports and comparisons

BenchmarkDotNet writes its logs and `*-report-full.json` below the directory
given with `--artifacts`. Use a fresh directory for every run.

Compare runs only with the same workload, parameters, job settings, engine
image, runtime and host. A measurement on one host or runtime patch does not
establish a general speedup or a guaranteed allocation size.
