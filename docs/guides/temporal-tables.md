# Temporal tables

The provider exposes one system-versioned temporal model and query contract
across all supported engines. MariaDB uses its native temporal implementation;
MySQL uses a provider-owned InnoDB history table and transactional triggers.
The public model API remains portable while the capability contract reports
native, emulated, and engine-unsupported behavior separately.

## Support matrix

| Contract | MySQL 8.4 / 9.7 LTS | MariaDB 10.11 / 11.4 / 11.8 / 12.3 LTS |
| --- | --- | --- |
| System-versioned temporal storage | Provider-emulated with InnoDB history and triggers | Native |
| Portable temporal query operators | Supported | Supported |
| Application-time periods | No native engine feature | Typed native provider contract |
| Bitemporal storage | No native engine feature | Typed native provider contract |
| `FOR PORTION OF` update / delete | No native engine feature | Typed native provider contract |

## Configure a temporal Entity

```csharp
modelBuilder.Entity<Employee>(entity =>
{
    entity.ToTable(
        "Employees",
        table => table.IsTemporal(temporal =>
        {
            temporal.UseHistoryTable("EmployeeHistory");
            temporal.HasPeriodStart("ValidFrom").HasColumnName("ValidFrom");
            temporal.HasPeriodEnd("ValidTo").HasColumnName("ValidTo");
        }));

    entity.HasKey(employee => employee.Id);
});
```

The two period properties are shadow properties unless the entity declares
matching CLR properties. They use `datetime(6)` on the MySQL emulation route
and generated `timestamp(6)` row-start / row-end columns on native MariaDB.
Names are explicit so migrations, reverse engineering, and generated model
code round-trip the same contract.

An `OwnsOne` mapping that shares the same physical table inherits the complete
system-time contract by convention. Do not repeat `IsTemporal`, history-table,
or period-column configuration on that owned type. An explicit conflicting
mapping still fails model validation, and an owned type mapped to a separate
table remains non-temporal unless that table is configured as temporal.

Temporal tables participate in `EnsureCreated`, ordinary migrations, migration
scripts, and reverse engineering. MariaDB 11.4 and later expose period metadata
through dedicated information-schema catalogs. MariaDB 10.11 exposes system
boundaries through `GENERATION_EXPRESSION`; application periods are reconstructed
from the server's canonical `SHOW CREATE TABLE` output without inferring user
naming. MySQL emulation is recognized only when the complete, strict provider
marker and its current/history/trigger topology agree; partial or user-authored
lookalikes are not silently classified as temporal tables.

## Query temporal history

All temporal boundaries must have `DateTimeKind.Utc`. Every temporal root is
no-tracking because a result can contain several versions with the same primary
key.

```csharp
var atInstant = await context.Employees
    .TemporalAsOf(utcInstant)
    .Where(employee => employee.DepartmentId == departmentId)
    .ToListAsync(cancellationToken);

var completeHistory = await context.Employees
    .TemporalAll()
    .Select(employee => new
    {
        employee.Id,
        employee.Name,
        ValidFrom = EF.Property<DateTime>(employee, "ValidFrom"),
        ValidTo = EF.Property<DateTime>(employee, "ValidTo"),
    })
    .ToListAsync(cancellationToken);
```

The complete operator set is:

- `TemporalAsOf(utcPointInTime)` returns the version current at one instant.
- `TemporalFromTo(utcFrom, utcTo)` returns versions overlapping a half-open
  range.
- `TemporalBetween(utcFrom, utcTo)` also includes a version ending at the upper
  boundary.
- `TemporalContainedIn(utcFrom, utcTo)` returns versions whose complete
  lifetime is contained in the inclusive range.
- `TemporalAll()` returns current and historical versions.

The native MariaDB route emits `FOR SYSTEM_TIME`. The MySQL route queries a
`UNION ALL` of the current and history tables with equivalent boundary
predicates. `ExecuteUpdate` and `ExecuteDelete` reject temporal roots because
historical versions are immutable query results, not mutation targets.

EF Core expands owned navigations when their owner is materialized, including
when `Include` is absent or `IgnoreAutoIncludes()` is used. A temporal entity
query therefore rejects a separately stored, non-temporal owned collection:
combining historical owner rows with current dependent rows would describe no
consistent database instant. Map that owned table as temporal, or project only
the required columns from the temporal table. Same-table `OwnsOne` values are
part of the temporal row and remain available in such projections.

## Schema safety

MariaDB does not guarantee correct history after structural `ALTER TABLE`
operations on a system-versioned table. The provider therefore rejects native
temporal add, alter, drop, rename-column, and rename-table operations instead
of enabling MariaDB's history-altering compatibility switch. Convert the table
to an ordinary table in one explicit migration, perform the structural change,
and enable system versioning again only after accepting that the prior history
has been removed.

The temporal-to-ordinary transition is marked destructive. Its native MariaDB
DDL scopes `system_versioning_alter_history=KEEP` to the single atomic
deactivation statement; it does not leak a session setting. The transition
drops system versioning, the period, and the period columns together.

MySQL emulation has different safety constraints:

- current and history tables use InnoDB so a trigger failure rolls back the
  complete statement
- deterministic `BEFORE` / `AFTER` triggers maintain microsecond UTC periods
  and copy old versions to history
- generated columns are copied by their expressions because MySQL prohibits
  `OLD` and `NEW` references to generated columns
- temporal foreign keys cannot use `Cascade` or `SetNull`, because MySQL does
  not activate triggers for cascaded foreign-key actions

MariaDB temporal entities cannot map generated columns because MariaDB does
not allow generated columns in a system-versioned table. The model validator
reports these invalid combinations before SQL generation.

### Schema changes on MySQL

A migration can add, alter, drop, and rename several columns of an emulated
temporal table. It can also rename the table or its history table in the same
step. The provider applies every column change to the history table and builds
the triggers again after each operation, from the columns the table has at that
point. A data statement between two column changes therefore writes the history
too.

When a migration makes a table temporal and adds columns to it, the scaffolded
migration activates the history after the last added column.

Dropping a generated column needs a mark, because the provider sees only the
model after the migration. Migrations scaffolded with 10.7.2 or later contain it.
In an older migration that changes a column, then runs a data statement, and
only then drops the generated column, the data statement fails with `The value
specified for generated column ... is not allowed`. Add the mark to the drop:

```csharp
migrationBuilder.DropColumn(name: "Total", table: "Orders")
    .Annotation("Doka:MySql:TemporalSourceIsGenerated", true);
```

Use the standard column operations for these changes. A
[custom migration-operation handler](migration-operation-handlers.md) that
renders several column changes of one emulated temporal table is not supported.

## Configure application time and bitemporal storage

MariaDB application-time periods and bitemporal tables use typed model,
migration, reverse-engineering, and mutation APIs. MySQL rejects these exact
contracts as engine limitations because MySQL 8.4 / 9.7 have no corresponding
period grammar.

```csharp
modelBuilder.Entity<Price>(entity =>
{
    entity.ToTable(
        "Prices",
        table => table.IsBitemporal(
            systemTime =>
            {
                systemTime.UseHistoryTable("PriceHistory");
                systemTime.HasPeriodStart("RecordedFrom");
                systemTime.HasPeriodEnd("RecordedTo");
            },
            applicationTime =>
            {
                applicationTime.HasPeriodName("BusinessValidity");
                applicationTime.HasPeriodStart(price => price.ValidFrom);
                applicationTime.HasPeriodEnd(price => price.ValidTo);
            }));

    entity.HasKey(price => new { price.Id, price.ValidFrom, price.ValidTo })
        .UseWithoutOverlaps();
});
```

The parameterless application-time overload creates the conventional shadow
properties `ValidFrom` and `ValidTo`. An action-based overload invokes the
callback first and adds a conventional endpoint only when that endpoint remains
unspecified. Explicit CLR or named endpoints therefore become the exact model
and migration property set; configuring only one endpoint intentionally keeps
the other conventional default.

`UseWithoutOverlaps()` is available on primary or unique keys and indexes. It
emits MariaDB's native period constraint instead of approximating overlap
validation in application code. Reverse engineering reads `PERIODS` and
`KEY_PERIOD_USAGE` on MariaDB 11.4 and later. On MariaDB 10.11 it tokenizes the
canonical table definition under a statement-local SQL mode. Both routes
reconstruct the period, bitemporal marker, overlap constraint, and identical
Fluent API without changing caller-owned session state.

Application-time mutation roots are half-open ranges. MariaDB splits affected
rows as required by its native period semantics:

```csharp
await context.Prices
    .ForPortionOf(validFrom, validTo)
    .ExecuteUpdateAsync(
        setters => setters.SetProperty(price => price.Amount, newAmount),
        cancellationToken);

await context.Prices
    .ForPortionOf(deleteFrom, deleteTo)
    .ExecuteDeleteAsync(cancellationToken);
```

`ForPortionOf` is deliberately a mutation-only, direct-table query root.
Materializing it, composing set operations, or using a multi-table delete is
rejected before invalid SQL is sent. The provider does not require raw SQL for
the supported update and delete contracts.

## Runnable verification

The [TemporalTablesAndCtes example](../../samples/TemporalTablesAndCtes/README.md)
creates, updates, and deletes a temporal row and verifies `TemporalAll` and
`TemporalAsOf`. The integration tests run the example on all six supported
LTS targets.

The live integration matrix additionally verifies every temporal query root,
half-open and inclusive interval endpoints, server-side aggregates, transaction
rollback, optimistic concurrency, session-state isolation, reverse-engineering
round trips, and the exact cancellation token delivered to the relational
command boundary. MariaDB 10.11, 11.4, 11.8, and 12.3 also execute the complete
bitemporal path from generated DDL and version-appropriate metadata readback
through typed portion updates and deletes. Separate command-operability
contracts exercise cancellation inside MySqlConnector against a running
database command.

## Related limitations

The cross-feature [limitations index](../limitations.md) identifies the exact
engine and EF Core boundaries. In particular, it records MariaDB structural
migration constraints, MySQL cascade restrictions on emulated temporal tables,
and the EF Core compiled-query-root boundary.

## Primary sources

All sources were retrieved on 2026-08-11.

- [MySQL 8.4 trigger syntax](https://dev.mysql.com/doc/refman/8.4/en/trigger-syntax.html)
- [MySQL 8.4 stored-program restrictions](https://dev.mysql.com/doc/refman/8.4/en/stored-program-restrictions.html)
- [MySQL 9.7 trigger syntax](https://dev.mysql.com/doc/refman/9.7/en/trigger-syntax.html)
- [MySQL 9.7 stored-program restrictions](https://dev.mysql.com/doc/refman/9.7/en/stored-program-restrictions.html)
- [MariaDB system-versioned tables](https://mariadb.com/docs/server/reference/sql-structure/temporal-tables/system-versioned-tables)
- [MariaDB application-time periods](https://mariadb.com/docs/server/reference/sql-structure/temporal-tables/application-time-periods)
- [MariaDB bitemporal tables](https://mariadb.com/docs/server/reference/sql-structure/temporal-tables/bitemporal-tables)
- [MariaDB `PERIODS` information-schema table](https://mariadb.com/docs/server/reference/system-tables/information-schema/information-schema-periods-table)
- [MariaDB `KEY_PERIOD_USAGE` information-schema table](https://mariadb.com/docs/server/reference/system-tables/information-schema/information-schema-key_period_usage-table)
- [MariaDB `SHOW CREATE TABLE`](https://mariadb.com/docs/server/reference/sql-statements/administrative-sql-statements/show/show-create-table)
- [MariaDB `ALTER TABLE`](https://mariadb.com/docs/server/reference/sql-statements/data-definition/alter/alter-table)
- [MariaDB `SET STATEMENT`](https://mariadb.com/docs/server/reference/sql-statements/administrative-sql-statements/set-commands/set-statement)
- [EF Core SQL Server temporal tables](https://learn.microsoft.com/en-us/ef/core/providers/sql-server/temporal-tables)
- [EF Core 10.0.10 SQL Server temporal query extensions](https://github.com/dotnet/efcore/blob/v10.0.10/src/EFCore.SqlServer/Extensions/SqlServerDbSetExtensions.cs)

Additional EF Core sources retrieved on 2026-08-18:

- [EF Core eager loading and owned-navigation behavior](https://learn.microsoft.com/en-us/ef/core/querying/related-data/eager)
- [EF Core 10.0.10 snapshot generator](https://github.com/dotnet/efcore/blob/v10.0.10/src/EFCore.Design/Migrations/Design/CSharpSnapshotGenerator.cs)
- [EF Core 10.0.10 SQL Server temporal annotation generator](https://github.com/dotnet/efcore/blob/v10.0.10/src/EFCore.SqlServer/Design/Internal/SqlServerAnnotationCodeGenerator.cs)
- [EF Core issue 29303: temporal table splitting](https://github.com/dotnet/efcore/issues/29303)
