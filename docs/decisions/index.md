# Decisions

| ID | Title | Status | Date | Supersedes | Superseded by | Amends | Amended by | Depends on |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| [D-001](D-001-ef-core-service-decorator.md) | Centralize EF Core service decoration | implemented | 2026-11-19 | - | - | - | - | - |
| [D-002](D-002-database-scoped-advisory-lock.md) | Scope migration advisory locks by database | implemented | 2026-11-19 | - | - | - | - | - |
| [D-003](D-003-hilo-state-cache-lifetime.md) | Bound and isolate shared HiLo state | implemented | 2026-11-19 | - | - | - | - | - |
| [D-004](D-004-engineprofile-modell.md) | Route engine behavior through EngineProfile | implemented | 2026-11-19 | - | - | - | D-024 | - |
| [D-005](D-005-scaffolding-loader-hierarchy.md) | Split reverse engineering into aspect loaders | implemented | 2026-11-19 | - | - | - | - | - |
| [D-006](D-006-default-decimal-breaking-change.md) | Use decimal(18,2) as the default mapping | implemented | 2026-11-19 | - | - | - | - | - |
| [D-007](D-007-multirow-insert-returning.md) | Use shape-aware multi-row INSERT and generated-value readback | implemented | 2026-11-19 | - | - | - | - | - |
| [D-008](D-008-public-api-vertrag.md) | Gate the public API with PublicApiAnalyzers | implemented | 2026-11-19 | - | - | - | - | - |
| [D-009](D-009-efcore-patch-coupling.md) | Support an EF Core patch range with a floor/latest matrix | implemented | 2026-12-06 | - | - | - | D-013, D-023 | - |
| [D-010](D-010-activity-meter-surface.md) | Emit a diagnostic triple for significant operations | implemented | 2026-11-19 | - | - | - | - | - |
| [D-011](D-011-spec-test-subklassen-strategie.md) | Adopt the official EF Core relational specification corpus | implemented | 2026-11-19 | - | - | - | D-021 | - |
| [D-012](D-012-spatial-engine-detail.md) | Adapt spatial materialization per engine | implemented | 2026-11-19 | - | - | - | - | - |
| [D-013](D-013-ef-core-11-upgrade.md) | Open EF Core 11 as an isolated major line | accepted | 2026-11-19 | - | - | D-009 | D-030 | - |
| [D-014](D-014-mysql-8.0-support.md) | Exclude MySQL 8.0 from the supported release matrix | accepted | 2026-11-19 | - | - | - | - | - |
| [D-015](D-015-json-query-warning-suppression.md) | Scope JSON query warning behavior to its fixture | implemented | 2026-11-19 | - | - | - | - | - |
| [D-016](D-016-scalar-convert-to-boolean-vocabulary.md) | Keep scalar boolean parsing aligned with the BCL | implemented | 2026-11-19 | - | - | - | - | - |
| [D-017](D-017-nativeaot-smoke-deferred.md) | Defer NativeAOT until the EF Core path is supportable | implemented | 2026-11-19 | - | - | - | - | - |
| [D-018](D-018-coverage-gate-calibration.md) | Enforce coverage by shipped assembly and risk-critical class | implemented | 2026-12-06 | - | - | - | D-023, D-033 | - |
| [D-019](D-019-performance-gate-architecture.md) | Gate performance from direct BenchmarkDotNet evidence | superseded | 2026-12-06 | - | D-032 | - | D-026 | - |
| [D-020](D-020-test-owned-database-lifecycle.md) | Make live tests own their database lifecycle | accepted | 2026-11-19 | - | - | - | - | - |
| [D-021](D-021-provider-completeness-and-spec-dispositions.md) | Enforce a zero provider-gap specification ledger | implemented | 2026-12-05 | - | - | D-011 | - | - |
| [D-022](D-022-madr-enterprise-profile.md) | Adopt MADR 4.0.0 with the Doka enterprise profile | implemented | 2026-12-06 | - | - | - | D-033 | - |
| [D-023](D-023-tiered-ci-verification.md) | Use tiered CI verification under a fixed runner budget | superseded | 2026-11-19 | - | D-025 | D-009, D-018 | - | - |
| [D-024](D-024-cte-and-temporal-table-contract.md) | Support native CTEs, directed joins, and portable temporal tables | accepted | 2026-11-19 | - | - | D-004 | D-031 | - |
| [D-025](D-025-public-repository-verification-model.md) | Qualify pull-request changes once and harden public workflows | accepted | 2026-12-06 | D-023 | - | - | D-026, D-030, D-033 | - |
| [D-026](D-026-release-qualification-and-paired-performance.md) | Qualify releases from PR-bound, tree-exact evidence | superseded | 2026-12-06 | - | D-033 | D-019, D-025 | D-030 | - |
| [D-027](D-027-migration-operation-handler-spi.md) | Expose exact-type migration operation handlers | implemented | 2026-11-19 | - | - | - | - | - |
| [D-028](D-028-explicit-nullability-backfills.md) | Require explicit migration data transformations | implemented | 2026-11-19 | - | - | - | - | - |
| [D-029](D-029-ownership-aware-connection-invariants.md) | Centralize ownership-aware connection invariants | implemented | 2026-11-19 | - | - | - | - | - |
| [D-030](D-030-release-lines-and-monotonic-publication.md) | Separate release-line qualification from current publication authority | implemented | 2026-12-06 | - | - | D-013, D-025, D-026 | D-033 | - |
| [D-031](D-031-query-and-direct-write-seams.md) | Keep query and direct-write execution behind bounded EF adapters | accepted | 2026-11-19 | - | - | D-024 | - | - |
| [D-032](D-032-benchmarks-without-a-gate.md) | Run benchmarks directly and gate nothing on their results | implemented | 2026-12-06 | D-019 | - | - | - | - |
| [D-033](D-033-shared-workflows-replace-repository-tooling.md) | Run verification and releases through the shared workflows | implemented | 2026-12-06 | D-026 | - | D-018, D-022, D-025, D-030 | - | - |

## Relationships

```mermaid
flowchart LR
    D_013["D-013"] -->|amends| D_009["D-009"]
    D_021["D-021"] -->|amends| D_011["D-011"]
    D_023["D-023"] -->|amends| D_009["D-009"]
    D_023["D-023"] -->|amends| D_018["D-018"]
    D_024["D-024"] -->|amends| D_004["D-004"]
    D_025["D-025"] -->|supersedes| D_023["D-023"]
    D_026["D-026"] -->|amends| D_019["D-019"]
    D_026["D-026"] -->|amends| D_025["D-025"]
    D_030["D-030"] -->|amends| D_013["D-013"]
    D_030["D-030"] -->|amends| D_025["D-025"]
    D_030["D-030"] -->|amends| D_026["D-026"]
    D_031["D-031"] -->|amends| D_024["D-024"]
    D_032["D-032"] -->|supersedes| D_019["D-019"]
    D_033["D-033"] -->|amends| D_018["D-018"]
    D_033["D-033"] -->|amends| D_022["D-022"]
    D_033["D-033"] -->|amends| D_025["D-025"]
    D_033["D-033"] -->|amends| D_030["D-030"]
    D_033["D-033"] -->|supersedes| D_026["D-026"]
```
