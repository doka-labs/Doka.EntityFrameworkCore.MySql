# Doka.EntityFrameworkCore.MySql

[![CI](https://github.com/doka-labs/Doka.EntityFrameworkCore.MySql/actions/workflows/ci.yml/badge.svg)](https://github.com/doka-labs/Doka.EntityFrameworkCore.MySql/actions/workflows/ci.yml)
[![NuGet MySQL / MariaDB](https://img.shields.io/nuget/v/Doka.EntityFrameworkCore.MySql.svg?label=NuGet%20MySQL%20%2F%20MariaDB)](https://www.nuget.org/packages/Doka.EntityFrameworkCore.MySql)
[![NuGet NetTopologySuite](https://img.shields.io/nuget/v/Doka.EntityFrameworkCore.MySql.NetTopologySuite.svg?label=NuGet%20NetTopologySuite)](https://www.nuget.org/packages/Doka.EntityFrameworkCore.MySql.NetTopologySuite)
[![NuGet Caching](https://img.shields.io/nuget/v/Doka.Caching.MySql.svg?label=NuGet%20Caching)](https://www.nuget.org/packages/Doka.Caching.MySql)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![OpenSSF Scorecard](https://api.scorecard.dev/projects/github.com/doka-labs/Doka.EntityFrameworkCore.MySql/badge)](https://scorecard.dev/viewer/?uri=github.com/doka-labs/Doka.EntityFrameworkCore.MySql)
[![OpenSSF Best Practices](https://www.bestpractices.dev/projects/13999/badge)](https://www.bestpractices.dev/projects/13999)

`Doka.EntityFrameworkCore.MySql` is an Entity Framework Core 11 provider for
MySQL and MariaDB, built on the asynchronous
[`MySqlConnector`](https://mysqlconnector.net/) ADO.NET driver. It provides one
EF Core model across both database families while keeping engine differences
explicit, testable, and observable.

- **Engine-aware migrations and scaffolding:** advisory-lock protection,
  idempotent scripts, rename and sequence handling, generated and invisible
  columns, physical index-key budgets, spatial indexes, JSON aliases, and
  custom migration-operation handlers.
- **Portable temporal modeling:** native MariaDB system, application, and
  bitemporal tables plus provider-owned MySQL history-table emulation behind
  one model and query API.
- **MySQL-family query translation:** JSON functions, regular expressions,
  full-text search, scalar `Like<T>`, CTE composition, statement-local
  materialized sources, directed `StraightJoin` edges, bulk update/delete,
  and engine-specific SQL selected from declared capabilities.
- **Provider-owned type mappings:** JSON DOM types, `Binary16`, `Char36`, and
  opt-in MariaDB-native `UUID` GUID storage, temporal CLR types, generated
  defaults, complex types, and optional NetTopologySuite geometries.
- **Production behavior:** transient-failure retries, savepoints, connection
  pooling, shape-aware generated-value readback, structured diagnostics,
  trimming analysis, compiled models, and precompiled query coverage.
- **Standalone distributed caching:** standard .NET cache contracts,
  database-UTC expiration, buffer-based reads, and bounded expired-row cleanup
  without an EF Core dependency.

## Contents

- [When to consider](#when-to-consider)
- [Release lines](#release-lines)
- [Packages](#packages)
- [Prerequisites](#prerequisites)
- [Installation](#installation)
- [Quick start](#quick-start)
- [Documentation](#documentation)
- [Community and support](#community-and-support)
- [License](#license)

## When to consider

Consider Doka when an application needs these explicit MySQL and MariaDB
contracts:

- **Qualified support boundaries:** Six named LTS lines are tested against
  exact, digest-pinned server images. Other lines are rejected by default;
  the explicit compatibility mode has no support guarantee and emits a
  diagnostic. See [Platform matrix](docs/support-and-qualification.md#platform-matrix).
- **Portable temporal modeling:** One model and query API uses MariaDB-native
  temporal tables or provider-owned MySQL history-table emulation, according
  to the selected engine. See [Temporal tables](docs/guides/temporal-tables.md).
- **Extensible migrations:** Extension packages can handle their own custom
  migration operations through a public SPI without replacing the provider's
  SQL generator. See [Migration operation handlers](docs/guides/migration-operation-handlers.md).
- **Directed query composition:** `WithMaterializedSource` binds repeated
  references to one completed SQL source; `StraightJoin` directs one selected
  inner-join edge without changing ordinary joins or result ordering. Neither
  operator guarantees a faster query. See
  [CTEs and query composition](docs/guides/ctes.md).
- **Physical index-key fidelity:** Implicit indexed lengths account for the
  complete key's byte budget while explicit lengths and prefixes remain
  application-owned. Known oversized definitions fail instead of silently
  changing index semantics. See
  [Index key byte fidelity](docs/guides/provider-configuration.md#index-key-byte-fidelity).
- **Shape-aware generated-value readback:** Eligible MySQL multi-row inserts
  with known physical keys use one insert and one ordinal-checked readback
  under transaction protection. Other shapes retain their fallbacks; this is
  not a blanket throughput guarantee. See
  [Generated-value readback](docs/guides/provider-configuration.md#generated-value-readback).

Doka is not a drop-in replacement for Pomelo-derived providers. Existing
applications must review provider APIs, mappings, and migration history; start
with [Migrating from Pomelo](docs/guides/migrating-from-pomelo.md).

Choose another provider or verify the target yourself when one of these
boundaries matters:

- `MySqlConnector` is the only supported ADO.NET driver.
- Azure Database for MySQL is not yet an advertised compatibility target.
- Amazon Aurora MySQL is intentionally outside the supported scope.
- Unsupported query translations fail instead of falling back to client
  evaluation.
- EF provider NativeAOT readiness remains blocked by upstream EF Core
  precompiled-query constraints; trimming is continuously validated. The
  standalone cache has no EF Core dependency and is verified separately.

[Limitations](docs/limitations.md) is the canonical list of what the engines
and EF Core do not offer. A gap the provider could close is a defect and does
not belong in that list.

## Release lines

| Doka line | .NET / EF Core | Branch | Maintenance scope |
| --- | --- | --- | --- |
| 11.x | .NET 11 / EF Core 11 | [`main`](https://github.com/doka-labs/Doka.EntityFrameworkCore.MySql/tree/main) | Primary development and release line. |
| 10.x | .NET 10 / EF Core 10 | [`maintenance/10.x`](https://github.com/doka-labs/Doka.EntityFrameworkCore.MySql/tree/maintenance/10.x) | Compatible bug fixes, security fixes and supported dependency servicing. |

The EF Core version applies to the provider and spatial extension; the
standalone cache has no EF Core dependency. A newer main line does not by
itself end servicing of an older supported line. Available package versions
and prerelease status are listed in
[GitHub Releases](https://github.com/doka-labs/Doka.EntityFrameworkCore.MySql/releases)
and on the NuGet package pages above.

Doka servicing for each package major ends no later than the official end of
support for its corresponding .NET major. There is no extended Doka support
after that .NET version reaches end of support. Microsoft's current
[.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
lists **2028-11-14** for both .NET 10 (LTS) and .NET 11 (STS), verified on
2026-11-19. Supported applications must use serviced .NET patches; see
[Maintenance](docs/support-and-qualification.md#maintenance) for the scope of
each line and [Release lines](docs/operations/release-lines.md) for how a line
is released.

## Packages

| Package | Purpose |
| --- | --- |
| [`Doka.EntityFrameworkCore.MySql`](https://www.nuget.org/packages/Doka.EntityFrameworkCore.MySql) | Core EF Core provider, migrations, scaffolding, type mappings, and query translation |
| [`Doka.EntityFrameworkCore.MySql.NetTopologySuite`](https://www.nuget.org/packages/Doka.EntityFrameworkCore.MySql.NetTopologySuite) | Optional NetTopologySuite mappings, spatial indexes, scaffolding, and spatial query translation |
| [`Doka.Caching.MySql`](https://www.nuget.org/packages/Doka.Caching.MySql) | Standalone .NET 11 `IDistributedCache` and `IBufferDistributedCache` implementation; available on the stable line from 10.1.0 |

The cache package, connection-string detection, and scalar `Like<T>` are
available from [10.1.0](CHANGELOG.md) and remain part of the 11.x line. They are
not present in the `10.0.0` packages.

All three packages of a release carry the same version.

## Prerequisites

- An application targeting .NET 11
- EF Core `>= 11.0.0` and `< 11.1.0` for the provider and spatial extension
- MySqlConnector 2.x or 3.x; the package range is `>= 2.6.1` and `< 4.0.0`
  (2.6.1 fixes [GHSA-473q-m89c-ghf8](https://github.com/advisories/GHSA-473q-m89c-ghf8)).
- A supported MySQL or MariaDB server from the matrix below

The default resolution remains 2.6.1; review the
[driver compatibility notes](docs/guides/resilience-and-topology.md#mysqlconnector-3)
before selecting MySqlConnector 3.x.

### Supported engines

| Engine | Supported line | JSON storage | Sequences | `RETURNING` | Temporal tables |
| --- | --- | --- | --- | --- | --- |
| MySQL | 8.4 LTS | native | emulated | unavailable in the engine | provider emulation |
| MySQL | 9.7 LTS | native | emulated | unavailable in the engine | provider emulation |
| MariaDB | 10.11 LTS | validated alias | native | native | native |
| MariaDB | 11.4 LTS | validated alias | native | native | native |
| MariaDB | 11.8 LTS | validated alias | native | native | native |
| MariaDB | 12.3 LTS | validated alias | native | native | native |

All six lines provide native CTE support. The exact qualified patch pins,
lifecycle sources, and unsupported-version policy are in the
[platform matrix](docs/support-and-qualification.md#platform-matrix).

Unsupported server releases are rejected by default; the
[platform matrix](docs/support-and-qualification.md#platform-matrix)
describes the explicit compatibility mode.

Building the repository itself requires the exact .NET SDK declared in
[`global.json`](global.json). Docker is required only for the tests, samples
and benchmarks that need a database server; see
[Contributing](CONTRIBUTING.md).

## Installation

Install the provider for .NET 11 with an explicit package version:

```bash
dotnet package add Doka.EntityFrameworkCore.MySql --version 11.0.0
```

Add the spatial extension only when the model uses NetTopologySuite types:

```bash
dotnet package add Doka.EntityFrameworkCore.MySql.NetTopologySuite --version 11.0.0
```

Install the standalone distributed cache only when the application needs a
MySQL or MariaDB-backed `IDistributedCache`:

```bash
dotnet package add Doka.Caching.MySql --version 11.0.0
```

For reproducible installs, add `--version` followed by the exact version from
the [GitHub release](https://github.com/doka-labs/Doka.EntityFrameworkCore.MySql/releases)
or NuGet.org package page.

To consume the .NET 10 line, pin its version explicitly:

```bash
dotnet package add Doka.EntityFrameworkCore.MySql --version 10.7.0
```

Regenerate application compiled models with EF Core 11 when moving to 11.x.
When upgrading from a version before 10.6.4, regenerate existing compiled
models to adopt the corrected
[fixed binary byte-array reader](docs/guides/provider-configuration.md#fixed-binary-byte-arrays).
Applications using the optional SafeMigrations MySQL adapter must verify that
its published dependency range admits the selected version. The
[changelog](CHANGELOG.md) lists the changes of every version.

## Quick start

Configure the provider with the database family and server release line, then
use the normal EF Core APIs:

```csharp
using Doka.EntityFrameworkCore.MySql;
using Microsoft.EntityFrameworkCore;

var connectionString =
    "Server=localhost;Database=my_app;User ID=app;Password=secret;";

var serverVersion = MySqlServerVersion.MySql(new Version(8, 4, 0));

var options = new DbContextOptionsBuilder<AppDbContext>()
    .UseMySql(connectionString, serverVersion)
    .Options;

await using var context = new AppDbContext(options);

await context.Database.EnsureCreatedAsync();
context.Products.Add(new Product { Name = "Widget", Price = 9.99m });
await context.SaveChangesAsync();

var products = await context.Products
    .AsNoTracking()
    .OrderBy(product => product.Name)
    .ToListAsync();
```

`EnsureCreatedAsync()` keeps this first-use example small. Applications whose
schema evolves should use [EF Core migrations](#migrations) instead.

The examples use this context and entity; the complete runnable project is
[samples/GettingStarted](samples/GettingStarted).

```csharp
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();
}

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
}
```

MariaDB uses the same provider surface with a different version factory:

```csharp
var serverVersion = MySqlServerVersion.MariaDb(new Version(11, 8, 0));
```

The `context.Database.IsMariaDb()` extension reports the family configured by
`UseMySql` without database I/O. It does not inspect the connected server.
See [Provider configuration](docs/guides/provider-configuration.md).

When the exact server version is not known during configuration, detect it from
an open connection:

<!-- readme-autodetect-snippet begin -->

```csharp
using Doka.EntityFrameworkCore.MySql;
using MySqlConnector;

var connectionString =
    "Server=localhost;Database=my_app;User ID=app;Password=secret;";

await using var connection = new MySqlConnection(connectionString);
await connection.OpenAsync();

var serverVersion = MySqlServerVersion.AutoDetect(connection);
```

<!-- readme-autodetect-snippet end -->

The new connection-string overload manages the temporary connection itself:

```csharp
var serverVersion = MySqlServerVersion.AutoDetect(connectionString);
```

It opens synchronously once and disposes the connection on success or failure.
Reuse the descriptor for an unchanged server target instead of detecting it
for every context. Both detection paths use `SupportedOnly` by default; see
[Provider configuration](docs/guides/provider-configuration.md).

### Dependency injection

Register a context with a connection string:

```csharp
services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(
        connectionString,
        MySqlServerVersion.MySql(new Version(8, 4, 0))));
```

For centralized pooling and connector logging, register a
`MySqlDataSource` instead:

```csharp
var dataSourceConnectionString = new MySqlConnectionStringBuilder(connectionString)
{
    GuidFormat = MySqlConnector.MySqlGuidFormat.Binary16,
}.ConnectionString;

var dataSource = new MySqlDataSourceBuilder(dataSourceConnectionString)
    .UseLoggerFactory(loggerFactory)
    .Build();

services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(
        dataSource,
        MySqlServerVersion.MySql(new Version(8, 4, 0))));
```

The provider also accepts an existing `DbConnection`. See
[Host integration](docs/guides/host-integration-examples.md) for connection ownership, pooling, retry,
health-check, and telemetry guidance.

Provider-owned connection strings are normalized to Doka's Binary16 connector
transport. Caller-owned connections and data sources must already specify
`GuidFormat=Binary16`; Doka validates them without mutation. Every connection
path rejects `UseAffectedRows=true` because EF optimistic concurrency requires
matched-row semantics.

### Retry transient failures

```csharp
options.UseMySql(connectionString, serverVersion, mysql =>
    mysql.EnableRetryOnFailure(maxRetryCount: 5));
```

### Require server-side user variables

Libraries or applications that use session-local `@name` variables can require
the connector capability through provider configuration:

```csharp
options.UseMySql(connectionString, serverVersion, mysql =>
    mysql.RequireUserVariables());
```

Doka adds `AllowUserVariables=true` when an owned connection string omits it.
Borrowed connections and data sources must configure it explicitly because
Doka never rebuilds caller-owned objects. See
[Provider configuration](docs/guides/provider-configuration.md) for runtime replacement and
ownership rules.

### Choose GUID storage

```csharp
options.UseMySql(connectionString, serverVersion, mysql =>
    mysql.DefaultGuidFormat(
        Doka.EntityFrameworkCore.MySql.MySqlGuidFormat.Char36));

modelBuilder.Entity<OrderWithGuid>()
    .Property(order => order.Id)
    .HasMySqlGuidFormat(
        Doka.EntityFrameworkCore.MySql.MySqlGuidFormat.Binary16);
```

On MariaDB 10.7 or later, use `MySqlGuidFormat.Uuid` as a context
default or property override to store a `Guid` in the native `uuid` type.
This is opt-in: existing `Binary16` and `Char36` mappings do not change.
Native `uuid` uses 16-byte server storage but textual connector values;
it is not byte-for-byte interchangeable with `binary(16)`. Stage and verify
any conversion of existing columns rather than altering them in place. Native
UUID ordering can also differ from `Char36` and `Binary16`; see
[Limitations](docs/limitations/database-engines.md).

Parameterized GUID collections retain the effective property mapping.
[Provider configuration](docs/guides/provider-configuration.md) describes the
collection transport, its JSON alternative and the measured trade-off.

### Configure temporal tables

```csharp
modelBuilder.Entity<Employee>().ToTable(
    "Employees",
    table => table.IsTemporal(temporal =>
    {
        temporal.UseHistoryTable("EmployeeHistory");
        temporal.HasPeriodStart("ValidFrom");
        temporal.HasPeriodEnd("ValidTo");
    }));

var history = await context.Employees
    .TemporalAll()
    .OrderBy(employee => EF.Property<DateTime>(employee, "ValidFrom"))
    .ToListAsync();
```

See [Temporal tables](docs/guides/temporal-tables.md) and
[Common table expressions](docs/guides/ctes.md) for portability rules,
shared materialized sources, directed `StraightJoin` edges, and complete query
examples.

### Enable spatial support

After installing the NetTopologySuite package, activate it in provider
options:

```csharp
options.UseMySql(connectionString, serverVersion, mysql =>
    mysql.UseNetTopologySuite());

modelBuilder.Entity<Place>()
    .Property(place => place.Location)
    .HasColumnType("point")
    .HasSrid(4326);

modelBuilder.Entity<Place>()
    .HasIndex(place => place.Location)
    .IsSpatial();
```

### Migrations

The provider uses the standard EF Core tooling:

```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

Concurrent migrators are serialized with a dedicated advisory lock. Custom
packages can add exact migration-operation handlers without replacing the
provider SQL generator; see
[Migration operation handlers](docs/guides/migration-operation-handlers.md).

Existing Pomelo applications should start with
[Migrating from Pomelo](docs/guides/migrating-from-pomelo.md). It distinguishes
API changes from schema changes and preserves deployed migration history.

### Distributed caching

`Doka.Caching.MySql` provides `IDistributedCache` and
`IBufferDistributedCache` for MySQL and MariaDB. It is a standalone .NET 11
package: neither the EF Core provider nor a `DbContext` is required.

First, generate the cache table script for an existing database:

```csharp
using Doka.Caching.MySql;

var script = MySqlCacheSchema.GetCreateScript("app_cache", "DistributedCache");
Console.WriteLine(script);
```

Review and execute the script separately during deployment. Registration and
cache operations never create or upgrade database objects. When replacing
another cache implementation, provision a new Doka cache table.

Register the cache with the application's connection string:

```csharp
using Doka.Caching.MySql;
using Microsoft.Extensions.DependencyInjection;

services.AddDistributedMySqlCache(options =>
{
    options.ConnectionString = connectionString;
    options.SchemaName = "app_cache";
    options.TableName = "DistributedCache";
});
```

Inject `IDistributedCache` and pass the operation's cancellation token:

```csharp
using Microsoft.Extensions.Caching.Distributed;

await cache.SetStringAsync(
    "greeting",
    "Hello from Doka",
    new DistributedCacheEntryOptions
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10),
        SlidingExpiration = TimeSpan.FromMinutes(2),
    },
    cancellationToken);

var greeting = await cache.GetStringAsync("greeting", cancellationToken);
```

Both interfaces resolve the same singleton. Expiration uses database UTC;
absolute deadlines cap sliding refreshes. For binary payloads,
`IBufferDistributedCache` reads into caller-owned buffers without an extra
value-sized result array. The application identity needs only `SELECT`,
`INSERT`, `UPDATE`, and `DELETE` on the deployed table.

See [Distributed cache](docs/guides/distributed-cache.md) for data-source ownership,
concurrency, cleanup, schema deployment, and buffer usage.

## Documentation

Six provider contracts were added in 10.7.0 and are part of 11.x. Existing
applications opt into these APIs explicitly.

| Feature | Contract and guide |
| --- | --- |
| [Application text defaults](docs/guides/default-text-options.md) | Configure charset/collation fallbacks once; explicit mappings and JSON contracts keep precedence. |
| [Locking reads](docs/guides/locking-reads.md) | Typed update/share/NOWAIT/SKIP LOCKED policies with explicit transaction and query-shape boundaries. |
| [Scoped CTEs](docs/guides/ctes.md) | Ordinary binding and bounded UNION ALL recursion; materialized-source sharing remains a separate choice. |
| [Window functions](docs/guides/window-functions.md) | Fluent typed calculations, frames and qualified ordered indexed LINQ at explicit relational scopes. |
| [INSERT SELECT](docs/guides/insert-select.md) | Typed assignments into a mapped physical target, without materializing source rows. |
| [UPSERT](docs/guides/upsert.md) | Bounded native conflict writes with native affected counts and no readback or tracker synchronization. |

- The [documentation index](docs/README.md) lists every guide, reference and
  explanation.
- The [API reference](https://doka-labs.github.io/Doka.EntityFrameworkCore.MySql/)
  describes every public type and member.
- The [samples](samples/README.md) are runnable projects for the common
  tasks.
- The [changelog](CHANGELOG.md) lists the changes of every version.

## Community and support

Use [GitHub Issues](https://github.com/doka-labs/Doka.EntityFrameworkCore.MySql/issues)
for reproducible defects, feature requests, compatibility reports, and usage
questions. Report suspected vulnerabilities privately through
[SECURITY.md](SECURITY.md).

- [Support](SUPPORT.md) describes the channels and what is maintained.
- [Contributing](CONTRIBUTING.md) documents repository setup, test tiers,
  coding conventions, public API governance, and pull-request requirements.
  Benchmarks are independent engineering feedback and never block a build, a
  test run or a release; see
  [Performance evidence](docs/performance/performance-evidence.md).
- The [code of conduct](https://github.com/doka-labs/.github/blob/main/CODE_OF_CONDUCT.md)
  applies to all project spaces.
- The [governance](https://github.com/doka-labs/.github/blob/main/GOVERNANCE.md)
  names the maintainer and how decisions are made.

## License

The product is MIT-licensed. See [LICENSE](LICENSE). The code of conduct is
separately licensed under
[CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/).
