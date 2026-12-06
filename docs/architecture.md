# Architecture

## System context

```mermaid
flowchart LR
  accTitle: System context
  accDescr: The shipped packages and the registry packages each takes directly.
  pkg_Doka_Caching_MySql["Doka.Caching.MySql"]
  pkg_Doka_EntityFrameworkCore_MySql["Doka.EntityFrameworkCore.MySql"]
  pkg_Doka_EntityFrameworkCore_MySql_NetTopologySuite["Doka.EntityFrameworkCore.MySql.NetTopologySuite"]
  reg_Microsoft_EntityFrameworkCore_Design(["Microsoft.EntityFrameworkCore.Design"])
  reg_Microsoft_EntityFrameworkCore_Relational(["Microsoft.EntityFrameworkCore.Relational"])
  reg_Microsoft_Extensions_Caching_Abstractions(["Microsoft.Extensions.Caching.Abstractions"])
  reg_Microsoft_Extensions_DependencyInjection_Abstractions(["Microsoft.Extensions.DependencyInjection.Abstractions"])
  reg_Microsoft_Extensions_Logging_Abstractions(["Microsoft.Extensions.Logging.Abstractions"])
  reg_Microsoft_Extensions_Options(["Microsoft.Extensions.Options"])
  reg_MySqlConnector(["MySqlConnector"])
  reg_NetTopologySuite(["NetTopologySuite"])
  reg_System_IO_Hashing(["System.IO.Hashing"])
  pkg_Doka_Caching_MySql --> reg_Microsoft_Extensions_Caching_Abstractions
  pkg_Doka_Caching_MySql --> reg_Microsoft_Extensions_DependencyInjection_Abstractions
  pkg_Doka_Caching_MySql --> reg_Microsoft_Extensions_Logging_Abstractions
  pkg_Doka_Caching_MySql --> reg_Microsoft_Extensions_Options
  pkg_Doka_Caching_MySql --> reg_MySqlConnector
  pkg_Doka_EntityFrameworkCore_MySql --> reg_Microsoft_EntityFrameworkCore_Design
  pkg_Doka_EntityFrameworkCore_MySql --> reg_Microsoft_EntityFrameworkCore_Relational
  pkg_Doka_EntityFrameworkCore_MySql --> reg_MySqlConnector
  pkg_Doka_EntityFrameworkCore_MySql --> reg_System_IO_Hashing
  pkg_Doka_EntityFrameworkCore_MySql_NetTopologySuite --> reg_NetTopologySuite
```

The packages are libraries inside the process of an application. EF Core owns
change tracking, the LINQ pipeline, model conventions and the production of
migration operations; the provider owns the mapping and the SQL semantics of
MySQL and MariaDB; MySqlConnector owns the wire protocol, authentication,
TLS, pooling and command transport.

## Shipped packages

| Package | Responsibility |
| --- | --- |
| `Doka.EntityFrameworkCore.MySql` | The runtime and design-time provider: context configuration, model annotations, query functions, temporal behavior, GUID formats, value generation, migrations, reverse engineering and the interface for migration-operation handlers. |
| `Doka.EntityFrameworkCore.MySql.NetTopologySuite` | The optional spatial extension: `UseNetTopologySuite()` adds spatial type mappings, member and method translation, scaffolding, spatial-index DDL and guarded geometry parsing. |
| `Doka.Caching.MySql` | The distributed cache: `IDistributedCache` and `IBufferDistributedCache` through one singleton and a MySqlConnector data source, registered with `AddDistributedMySqlCache(...)`; its table is created by a deployment, never at run time. |

## Runtime composition

`UseMySql(...)` adds an immutable options extension to EF Core's context
options. The extension registers provider services in EF Core's internal
service provider. Configuration accepts exactly one connection path: a
connection string, an existing `DbConnection`, or a `MySqlDataSource`.

The relational-connection boundary resolves ownership once. EF first resolves
an optional named connection string. Doka then validates the effective
MySqlConnector configuration and normalizes only provider-owned strings.
Caller-owned connections and data sources are inspected without reconstruction
and retained by reference. Runtime replacement passes through the same
boundary before EF accepts the new configuration.

```mermaid
flowchart LR
    accTitle: Connection ownership
    accDescr: UseMySql resolves the ownership of its input once. A provider-owned connection string is resolved, validated and normalized; a borrowed connection or data source is validated and kept as the same object. Both paths end at MySqlConnector.
    A[UseMySql input] --> B{Ownership}
    B -- Provider string --> C[EF resolves Name token]
    C --> D[Validate matched rows and explicit intent]
    D --> E[Normalize Binary16 transport]
    E --> F[Optionally require user variables]
    B -- Borrowed connection --> G[Validate effective configuration]
    B -- Borrowed data source --> G
    G --> H[Retain exact object]
    F --> I[MySqlConnector]
    H --> I
```

Matched-row semantics and the connector's `Binary16` GUID transport are
provider invariants, not optional tuning switches. Column-level GUID storage
remains owned by Doka type mappings, so `Char36`, `Binary16`, and opt-in
MariaDB-native `UUID` properties can coexist under one connector transport.
`RequireUserVariables()` adds one
immutable capability requirement: an omitted option can be enabled on an owned
string, while a borrowed input must already provide it. No connection-string
parsing occurs per command, parameter, row, or repeated open.

The declared `MySqlServerVersion` is resolved into an internal engine profile.
That profile separates two questions:

1. Does the engine and version implement a capability?
2. Does this provider support and expose that capability correctly?

Query, migration, scaffolding, and diagnostic code consume that shared answer.
They do not scatter independent engine-name and version comparisons across the
provider.

A cache created from a connection string owns its data source; a data source
that the application supplies stays owned by the application. The
[distributed cache guide](guides/distributed-cache.md) describes expiration,
concurrency, buffer ownership and cleanup.

## Query and update flow

```mermaid
flowchart LR
    accTitle: Query and update flow
    accDescr: A LINQ expression passes EF Core preprocessing and translation, the provider translators and the provider SQL generator, runs as a parameterized command through MySqlConnector, and its results are materialized through the provider type mappings.
    LINQ["LINQ expression"] --> EF["EF Core query preprocessing and translation"]
    EF --> TRANSLATE["Provider translators and SQL expression visitors"]
    TRANSLATE --> SQL["Provider query SQL generator"]
    SQL --> COMMAND["Parameterized MySqlCommand"]
    COMMAND --> DATABASE["MySqlConnector and database"]
    DATABASE --> MATERIALIZE["Provider type mapping and materialization"]
```

Ordinary values remain parameters. Provider-specific methods enter through
`EF.Functions` extensions and translator plugins. Unsupported server-side
behavior fails translation rather than silently moving predicates or updates
to the client.

`SaveChanges` uses EF Core modification commands and the provider update SQL
generator. Result propagation, generated values, batching, `RETURNING`, and
engine fallbacks remain explicit. Retry policy does not classify cancellation
or commit-unknown outcomes as safe by default.

The opt-in locking reads, recursive readers and direct writes reuse the
extraction, cache, diagnostics and connection ownership of EF Core through
typed policies at the execution point that consumes them
([D-031](decisions/D-031-query-and-direct-write-seams.md)).

## Model and storage flow

Public model-builder extensions write provider annotations. Conventions fill
safe defaults and propagate relational shape; the model validator rejects
conflicting or unsupported configurations before execution.

The type-mapping source owns the conversion between CLR values, store types,
SQL literals, and comparison semantics. GUID, JSON, temporal,
generated-column, and optional spatial behavior therefore remain consistent
across model validation, migrations, queries, updates, scaffolding, and
compiled models.

## Migration flow

```mermaid
flowchart LR
    accTitle: Migration flow
    accDescr: The model difference of EF Core becomes a sequence of migration operations, the provider generator renders each with its built-in renderer or the exact custom handler, and the validated commands run under the advisory lock through MySqlConnector.
    MODEL["EF Core model difference"] --> OPERATIONS["MigrationOperation sequence"]
    OPERATIONS --> GENERATOR["Provider migrations SQL generator"]
    GENERATOR --> RENDER["Built-in renderer or exact custom-handler dispatch"]
    RENDER --> COMMANDS["Validated command specifications"]
    COMMANDS --> LOCK["Advisory-lock-protected execution"]
    LOCK --> DATABASE["MySqlConnector and database"]
```

Built-in EF Core operations remain provider-owned. Extension packages may
register an exact custom `MigrationOperation` handler through the public SPI;
they cannot replace built-in DDL. The handler returns structured command and
session fragments so the provider can preserve transaction, cleanup,
diagnostic, and engine-capability contracts without parsing plugin SQL.

Migration execution uses a dedicated advisory-lock lifecycle to serialize
schema changes. MySQL emulation and MariaDB-native behavior share the public
model but remain separate implementation paths where engine semantics differ.

## Reverse-engineering flow

The database model factory reads supported catalogs and bounded
`SHOW CREATE TABLE` fallbacks through parameterized filters. Database metadata
is untrusted at the generated-source boundary. Identifiers pass EF Core naming
services and string content passes the owning C# literal encoder before model
code is emitted.

Design-time service registration decorates EF Core generators without assuming
that a specific command-line host has already registered the inner service.
The same provider contract therefore serves `dotnet ef`, programmatic
scaffolding, migration bundles, and compiled-model generation.

## Cross-cutting boundaries

### Security and privacy

The provider validates grammar tokens that cannot be parameters, centralizes
identifier and literal escaping, and treats server metadata and result
payloads as untrusted; its telemetry excludes SQL, credentials, raw object
names and exception messages. The
[security design](security/security-design.md) holds the threats, controls
and assurance cases.

### Diagnostics

Diagnostics use stable `MySqlEventId` values, bounded reason vocabularies,
activities and metrics, and report engine capability decisions without
connection or database payloads. The
[diagnostics guide](guides/diagnostics-and-observability.md) lists every
signal.

### Trimming and deployment

All three packages enable the trim and AOT analyzers.
`RuntimePostureTests` of the integration tests publishes and runs a trimmed
consumer of the provider and the spatial extension and a trimmed and a
NativeAOT consumer of the cache against the pinned MySQL 8.4 image; NativeAOT
for the provider is deferred under
[D-017](decisions/D-017-nativeaot-smoke-deferred.md).

| Consumer | Ordinary execution | Full-trim publish and execution | NativeAOT publish and execution |
| --- | --- | --- | --- |
| EF Core provider and spatial extension | Required | Required | Deferred under D-017 |
| Standalone cache, without EF Core | Required | Required | Required |

The run requires a clean source tree in the CI. A successful publish without
running the resulting binary is not enough.

## Verification architecture

Unit tests cover bounded algorithms and SQL fragments; functional tests run
the EF Core service, model, query, migration and scaffolding pipelines
without a server; specification tests adapt the relational specification
suites of EF Core; integration tests run supported behavior against every
engine line; the engine contracts run built and published output; the
samples prove public usage paths. Benchmarks are evidence and never block a
release. [Test ownership](support-and-qualification.md#test-ownership) lists
the projects.

### Source responsibilities

#### Doka.EntityFrameworkCore.MySql

```mermaid
flowchart LR
  accTitle: Areas of Doka.EntityFrameworkCore.MySql
  accDescr: The areas of Doka.EntityFrameworkCore.MySql and which area depends on which.
  area__root_["(root)"]
  area_Extensions["Extensions"]
  area_Internal["Internal"]
  area_Migrations["Migrations"]
  area_Properties["Properties"]
  area__root_ --> area_Extensions
  area__root_ --> area_Internal
  area_Extensions --> area__root_
  area_Extensions --> area_Internal
  area_Internal --> area__root_
  area_Internal --> area_Extensions
  area_Internal --> area_Migrations
  area_Migrations --> area__root_
  area_Migrations --> area_Internal
```

| Area | Uses |
| --- | --- |
| `(root)` | `Extensions`, `Internal` |
| `Extensions` | `(root)`, `Internal` |
| `Internal` | `(root)`, `Extensions`, `Migrations` |
| `Migrations` | `(root)`, `Internal` |
| `Properties` | - |

| Area | Decisions |
| --- | --- |
| `(root)` | - |
| `Extensions` | - |
| `Internal` | - |
| `Migrations` | - |
| `Properties` | - |

The main file of a provider service is its entry point, and feature partials
keep the implementation navigable without factories, virtual calls, service
registrations or allocations per operation; overrides that depend on the EF
Core version stay at their integration boundary so that a change can be
carried between the release lines.

`Internal` is divided by EF Core responsibility:

| Area | Responsibility |
| --- | --- |
| `Internal/Capabilities` | Resolve engine facts and provider support from the declared server family and version |
| `Internal/Infrastructure` | Bind options, service registration, and EF Core provider identity |
| `Internal/Metadata` | Apply and validate model conventions and provider annotations |
| `Internal/Query` | Translate LINQ members and methods and generate MySQL-family query SQL |
| `Internal/Update` | Generate modification commands, batching, and result propagation |
| `Internal/Storage` | Select relational type mappings, literals, comparers, and value generators |
| `Internal/Migrations` | Generate engine-aware DDL, advisory locks, and custom-operation commands |
| `Internal/Scaffolding` | Read database metadata and generate a provider model and source annotations |
| `Internal/Resilience` | Classify transient failures and coordinate retry semantics |
| `Internal/Diagnostics` | Emit bounded logs, metrics, activities, and stable event identifiers |

Within these areas the feature partials separate the following concerns:

- The migrations model differ groups system time, application time, database
  defaults, column projection, index evolution, and key transitions.
- Model validation separates system-time and application-time contracts from
  scalar, key, and index validation.
- Query translation separates query roots, JSON collection rowsets, JSON
  updates, materialized sources, and join extensions; the main visitor owns
  shared EF dispatch and service state.
- Migration column definitions own type and options rendering; column
  operations own mutation order, safety guards, and backfills.
- Reverse-engineering model projection separates column mappings, period
  metadata, and identifier generation from the ordered relational
  reconstruction pipeline.

#### Doka.EntityFrameworkCore.MySql.NetTopologySuite

```mermaid
flowchart LR
  accTitle: Areas of Doka.EntityFrameworkCore.MySql.NetTopologySuite
  accDescr: The areas of Doka.EntityFrameworkCore.MySql.NetTopologySuite and which area depends on which.
  area__root_["(root)"]
  area_Internal["Internal"]
  area_Properties["Properties"]
  area__root_ --> area_Internal
  area_Internal --> area__root_
```

| Area | Uses |
| --- | --- |
| `(root)` | `Internal` |
| `Internal` | `(root)` |
| `Properties` | - |

| Area | Decisions |
| --- | --- |
| `(root)` | - |
| `Internal` | - |
| `Properties` | - |

#### Doka.Caching.MySql

```mermaid
flowchart LR
  accTitle: Areas of Doka.Caching.MySql
  accDescr: The areas of Doka.Caching.MySql and which area depends on which.
  area__root_["(root)"]
  area_Internal["Internal"]
  area_Properties["Properties"]
  area__root_ --> area_Internal
  area_Internal --> area__root_
```

| Area | Uses |
| --- | --- |
| `(root)` | `Internal` |
| `Internal` | `(root)` |
| `Properties` | - |

| Area | Decisions |
| --- | --- |
| `(root)` | - |
| `Internal` | - |
| `Properties` | - |

### Test responsibilities and fixture ownership

```mermaid
flowchart LR
  accTitle: Verification
  accDescr: The packages that verify shipped packages, and the shipped packages their code depends on.
  pkg_BulkOperations["BulkOperations"]
  pkg_CharSetAndCollation["CharSetAndCollation"]
  pkg_CrudOperations["CrudOperations"]
  pkg_DistributedCache["DistributedCache"]
  pkg_DockerIntegration["DockerIntegration"]
  pkg_Doka_Caching_MySql["Doka.Caching.MySql"]
  pkg_Doka_Caching_MySql_RuntimeSmoke["Doka.Caching.MySql.RuntimeSmoke"]
  pkg_Doka_EntityFrameworkCore_MySql["Doka.EntityFrameworkCore.MySql"]
  pkg_Doka_EntityFrameworkCore_MySql_Benchmarks["Doka.EntityFrameworkCore.MySql.Benchmarks"]
  pkg_Doka_EntityFrameworkCore_MySql_Functional_Tests["Doka.EntityFrameworkCore.MySql.Functional.Tests"]
  pkg_Doka_EntityFrameworkCore_MySql_HostExamples["Doka.EntityFrameworkCore.MySql.HostExamples"]
  pkg_Doka_EntityFrameworkCore_MySql_Integration_Tests["Doka.EntityFrameworkCore.MySql.Integration.Tests"]
  pkg_Doka_EntityFrameworkCore_MySql_NetTopologySuite["Doka.EntityFrameworkCore.MySql.NetTopologySuite"]
  pkg_Doka_EntityFrameworkCore_MySql_RuntimeSmoke["Doka.EntityFrameworkCore.MySql.RuntimeSmoke"]
  pkg_Doka_EntityFrameworkCore_MySql_Tests["Doka.EntityFrameworkCore.MySql.Tests"]
  pkg_GeneratedColumns["GeneratedColumns"]
  pkg_GettingStarted["GettingStarted"]
  pkg_GuidFormats["GuidFormats"]
  pkg_InheritancePatterns["InheritancePatterns"]
  pkg_JsonColumns["JsonColumns"]
  pkg_MigrationsWorkflow["MigrationsWorkflow"]
  pkg_MultiTenancy["MultiTenancy"]
  pkg_PerformanceBestPractices["PerformanceBestPractices"]
  pkg_Relationships["Relationships"]
  pkg_RetryAndResilience["RetryAndResilience"]
  pkg_SpatialQueries["SpatialQueries"]
  pkg_SpecificationAdapters["SpecificationAdapters"]
  pkg_TemporalTablesAndCtes["TemporalTablesAndCtes"]
  pkg_BulkOperations --> pkg_Doka_EntityFrameworkCore_MySql
  pkg_CharSetAndCollation --> pkg_Doka_EntityFrameworkCore_MySql
  pkg_CrudOperations --> pkg_Doka_EntityFrameworkCore_MySql
  pkg_DistributedCache --> pkg_Doka_Caching_MySql
  pkg_DockerIntegration --> pkg_Doka_EntityFrameworkCore_MySql
  pkg_Doka_Caching_MySql_RuntimeSmoke --> pkg_Doka_Caching_MySql
  pkg_Doka_EntityFrameworkCore_MySql_Benchmarks --> pkg_Doka_Caching_MySql
  pkg_Doka_EntityFrameworkCore_MySql_Benchmarks --> pkg_Doka_EntityFrameworkCore_MySql
  pkg_Doka_EntityFrameworkCore_MySql_Benchmarks --> pkg_Doka_EntityFrameworkCore_MySql_NetTopologySuite
  pkg_Doka_EntityFrameworkCore_MySql_Functional_Tests --> pkg_Doka_EntityFrameworkCore_MySql
  pkg_Doka_EntityFrameworkCore_MySql_Functional_Tests --> pkg_Doka_EntityFrameworkCore_MySql_NetTopologySuite
  pkg_Doka_EntityFrameworkCore_MySql_HostExamples --> pkg_Doka_EntityFrameworkCore_MySql
  pkg_Doka_EntityFrameworkCore_MySql_Integration_Tests --> pkg_Doka_Caching_MySql
  pkg_Doka_EntityFrameworkCore_MySql_Integration_Tests --> pkg_Doka_EntityFrameworkCore_MySql
  pkg_Doka_EntityFrameworkCore_MySql_Integration_Tests --> pkg_Doka_EntityFrameworkCore_MySql_NetTopologySuite
  pkg_Doka_EntityFrameworkCore_MySql_RuntimeSmoke --> pkg_Doka_EntityFrameworkCore_MySql
  pkg_Doka_EntityFrameworkCore_MySql_RuntimeSmoke --> pkg_Doka_EntityFrameworkCore_MySql_NetTopologySuite
  pkg_Doka_EntityFrameworkCore_MySql_Tests --> pkg_Doka_Caching_MySql
  pkg_Doka_EntityFrameworkCore_MySql_Tests --> pkg_Doka_EntityFrameworkCore_MySql
  pkg_Doka_EntityFrameworkCore_MySql_Tests --> pkg_Doka_EntityFrameworkCore_MySql_NetTopologySuite
  pkg_GeneratedColumns --> pkg_Doka_EntityFrameworkCore_MySql
  pkg_GettingStarted --> pkg_Doka_EntityFrameworkCore_MySql
  pkg_GuidFormats --> pkg_Doka_EntityFrameworkCore_MySql
  pkg_InheritancePatterns --> pkg_Doka_EntityFrameworkCore_MySql
  pkg_JsonColumns --> pkg_Doka_EntityFrameworkCore_MySql
  pkg_MigrationsWorkflow --> pkg_Doka_EntityFrameworkCore_MySql
  pkg_MultiTenancy --> pkg_Doka_EntityFrameworkCore_MySql
  pkg_PerformanceBestPractices --> pkg_Doka_EntityFrameworkCore_MySql
  pkg_Relationships --> pkg_Doka_EntityFrameworkCore_MySql
  pkg_RetryAndResilience --> pkg_Doka_EntityFrameworkCore_MySql
  pkg_SpatialQueries --> pkg_Doka_EntityFrameworkCore_MySql
  pkg_SpatialQueries --> pkg_Doka_EntityFrameworkCore_MySql_NetTopologySuite
  pkg_SpecificationAdapters --> pkg_Doka_EntityFrameworkCore_MySql
  pkg_TemporalTablesAndCtes --> pkg_Doka_EntityFrameworkCore_MySql
```

Repository-owned tests group one observable behavior per case, with explicit
Arrange, Act, and Assert phases. Data theories expose independent inputs and
engine variants. Generated-model roundtrips, transaction recovery, and blocked
cleanup are coherent lifecycle contracts: their dependent steps remain together
so the state that makes a regression observable is retained.

Topic partials preserve xUnit class and method identities while separating
tests from fixture infrastructure and model declarations. Namespace-level
design-time fixture types retain their names because generated C# refers to
them. The inherited EF specification suite keeps its upstream contract shape.

Live test fixtures lazily seed each requested engine and own their cleanup.
Cases may reuse immutable data, but cannot depend on another case's mutations
or execution order. Connection factories stay together because the integration
schema scope is derived from their source file. Moving a test to a topic partial
must not move half of a fixture to a different schema or multiply its database
setup for every data row.

## Architectural invariants

1. `Doka.EntityFrameworkCore.MySql` does not use `Doka.EntityFrameworkCore.MySql.NetTopologySuite`.
2. `Doka.EntityFrameworkCore.MySql` does not use `Doka.Caching.MySql`.
3. `Doka.Caching.MySql` does not use `Doka.EntityFrameworkCore.MySql`.
4. `Doka.Caching.MySql` does not use `Doka.EntityFrameworkCore.MySql.NetTopologySuite`.
5. Engine differences flow through the engine profile; no other code compares
   server names or versions.
6. Provider configuration enters through EF Core options or model
   annotations, and cache configuration through its own validated options,
   never through process-wide mutable state.
7. Ordinary data remains parameterized; identifiers and literals use their
   own encoders.
8. Built-in migration operations cannot be claimed by a handler of another
   package.
9. Design-time metadata remains data until it is encoded for generated
   source.
10. Provider telemetry never carries sensitive application or database
    payloads.
11. Evidence describes the exact source and package bytes that produced it.

## Related documentation

- [Provider configuration](guides/provider-configuration.md)
- [Query functions](guides/query-functions.md)
- [Distributed cache](guides/distributed-cache.md)
- [Migration operation handlers](guides/migration-operation-handlers.md)
- [Support and qualification](support-and-qualification.md)
- [Security design](security/security-design.md)
- [Decisions](decisions/README.md)
- Microsoft, [Writing a database provider](https://learn.microsoft.com/en-us/ef/core/providers/writing-a-provider)
