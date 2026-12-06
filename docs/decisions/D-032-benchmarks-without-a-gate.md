---
id: D-032
status: implemented
date: 2026-12-06
decision-makers: [Dominic Kalkbrenner]
consulted: []
informed: ["@doka-labs/core-maintainers"]
scope: "Benchmark execution, evaluation of benchmark results, and their engineering scripts and workflow"
supersedes: [D-019]
superseded-by: []
amends: []
amended-by: []
madr-version: "4.0.0"
doka-profile-version: "1.0"
---

# D-032 -- Run benchmarks directly and gate nothing on their results

## Context and Problem Statement

D-019 gated performance from BenchmarkDotNet reports: a checked-in contract
named targets, profiles, workloads, family budgets, controls and soak budgets;
a shell runner started the database, ran the benchmarks and a soak; a gate in
the benchmark executable evaluated the reports; a scheduled workflow ran it for
every engine line.

The hosted workflow last ran on 2026-09-01 and was then disabled by hand. That
run failed on five of six engine lines because of elapsed-time values, which
later became diagnostics. Since then the gate rejected only allocation values
and four counted cleanup invariants, and nothing ran it automatically. Seven
local runs from .NET 10.0.11 to 11.0.0 kept every allocation limit, but two
cache-write benchmarks measured about 10 KiB or about 1 MiB from run to run on
the same runtime. A fixed allocation limit can therefore turn red without a
provider change, or be set so wide that it detects nothing.

Should benchmark results keep deciding anything in this repository?

## Decision Drivers

- No check may fail for reasons outside the repository, such as host load, a
  runtime patch or measurement variance.
- Resource cleanup must stay verified by deterministic tests.
- Engineering scripts and contracts should exist only where they decide
  something that is used.
- Benchmarks must stay easy to run and compare by hand.

## Considered Options

- Run benchmarks directly, without a gate
- Keep the gate and evaluator, remove only the runner script and the workflow
- Keep the complete gate as decided in D-019

## Decision Outcome

Chosen option: "Run benchmarks directly, without a gate", because no measured
value proved stable enough to decide anything, and the cleanup invariants are
covered by regular tests.

Benchmarks are started with BenchmarkDotNet through `dotnet run` against a
server started from `docker/compose.yml`. The engine lines and the provider
workloads are declared in the benchmark project. The performance contract, the
gate, the soak runner, the runner scripts and the benchmark workflow are
removed. No measured time, ratio, allocation or collection count rejects a
build, a test run, a workflow or a release.

### Consequences

- Good, because a run can no longer fail from host load, a runtime patch or an
  unstable measurement.
- Good, because the contract, the evaluator, the soak runner, two scripts, one
  workflow and their tests no longer need maintenance.
- Good, because the benchmarks start the same way as in the sibling
  repositories.
- Bad, because an allocation regression is no longer detected automatically;
  it shows only when someone runs and compares the benchmarks.
- Bad, because the retained measurements are records of their hosts and
  versions and no longer checked against current results.

### Confirmation

- `MySqlHiLoStateCacheTests`, `MySqlJsonValueComparersTests` and
  `MySqlMigrationConcurrencyTests` verify the bounded HiLo cache, the return of
  pooled buffers, also for streams written in parallel, and the release of the
  migration lock.
- `BenchmarkDatabaseTargetTests` verifies the six engine lines of the benchmark
  project.

## Pros and Cons of the Options

### Run benchmarks directly, without a gate

- Good, because nothing outside the repository can fail a check.
- Good, because it removes engineering code that decided nothing in practice.
- Bad, because regressions in allocation need a manual comparison.

### Keep the gate and evaluator, remove only the runner script and the workflow

- Good, because the allocation limits could still be evaluated by hand.
- Bad, because the contract and evaluator would remain without anything that
  runs them.
- Bad, because the unstable measurements would still need limits.

### Keep the complete gate as decided in D-019

- Good, because allocation limits and cleanup counts are checked in one place.
- Bad, because the workflow was already disabled and the limits cannot hold for
  unstable measurements.
- Bad, because it keeps a second engineering control plane next to the tests.

## More Information

This decision supersedes D-019. The paired comparison retired in
D-026 stays retired.

### Re-evaluation Triggers

- Re-evaluate when a shared benchmark step with reported, non-rejecting
  allocation comparisons exists in the shared workflows.
- Re-evaluate when an allocation regression reaches a release that a benchmark
  comparison would have shown.

### Decision History

- 2026-12-04: Decision recorded with status proposed.
- 2026-12-06: Status changed from proposed to accepted.
- 2026-12-06: Status changed from accepted to implemented.

### Implementation References

- `benchmarks/README.md`
- `benchmarks/Doka.EntityFrameworkCore.MySql.Benchmarks/BenchmarkDatabaseTarget.cs`
- `benchmarks/Doka.EntityFrameworkCore.MySql.Benchmarks/PerformanceWorkloadDefinition.cs`
- `docs/performance/performance-evidence.md`
- `docs/performance/performance-evidence-reference.md`

### Sources

- No external sources; repository evidence only.
