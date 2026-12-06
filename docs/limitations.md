# Limitations

## Inventory by responsibility

A behavior is listed here only when a supported database engine or EF Core
does not offer the contract it needs; what both can express, the provider
implements. The specification ledger
`tests/Doka.EntityFrameworkCore.MySql.Functional.Tests/Specification/SpecDispositions.json`
records every entry that excludes a specification test.

### MySQL and MariaDB

| Limitation | Effect | Details |
| --- | --- | --- |
| `MYSQL-MARIADB-SCALAR-STORED-FUNCTIONS` | A stored function that returns a parameterized rowset consumable in a `FROM` clause. MySQL and MariaDB stored functions are scalar routines. | [database-engines](limitations/database-engines.md#mysql-mariadb-scalar-stored-functions) |
| `MYSQL-MARIADB-TEMPORAL-MICROSECOND-PRECISION` | Lossless storage of the seventh fractional-second digit from .NET temporal values. Both engines store at most six digits. | [database-engines](limitations/database-engines.md#mysql-mariadb-temporal-microsecond-precision) |
| `MYSQL-MARIADB-JSON-DOCUMENT-VALIDATION` | Persisting malformed JSON so EF Core can exercise malformed-document materialization. The engines validate the value before it reaches the materializer. | [database-engines](limitations/database-engines.md#mysql-mariadb-json-document-validation) |
| `MYSQL-POINT-EMPTY` | A native empty `Point` value. MySQL 8.4 / 9.7 reject an empty Point, although it permits an empty GeometryCollection. | [database-engines](limitations/database-engines.md#mysql-point-empty) |
| `MYSQL-MARIADB-SPATIAL-ZM-ORDINATES` | Lossless native persistence of Z and M ordinates. The supported engines persist the XY coordinate pair. | [database-engines](limitations/database-engines.md#mysql-mariadb-spatial-zm-ordinates) |
| `MYSQL-MARIADB-SPATIAL-NORMALIZE` | Server-side NetTopologySuite `Normalize()` semantics for an arbitrary geometry. | [database-engines](limitations/database-engines.md#mysql-mariadb-spatial-normalize) |
| `MYSQL-SPATIAL-RELATE` | Evaluating an arbitrary DE-9IM pattern through `ST_Relate` on MySQL 8.4 / 9.7. | [database-engines](limitations/database-engines.md#mysql-spatial-relate) |
| `MYSQL-MARIADB-SPATIAL-REVERSE` | Reversing arbitrary geometry component order with server-side NetTopologySuite `Reverse()` semantics. | [database-engines](limitations/database-engines.md#mysql-mariadb-spatial-reverse) |
| `MARIADB-SPATIAL-BUFFER-STRATEGY` | Passing the NetTopologySuite quadrant-segment buffer strategy to MariaDB `ST_Buffer`; the supported versions accept the distance form only. | [database-engines](limitations/database-engines.md#mariadb-spatial-buffer-strategy) |
| `MARIADB-SPATIAL-COLLECT` | Server-side `ST_Collect` on the supported MariaDB lines. MariaDB documents the function as available from 12.0. | [database-engines](limitations/database-engines.md#mariadb-spatial-collect) |
| `MARIADB-SPATIAL-VALIDITY` | Server-side `ST_IsValid` on the supported MariaDB lines. MariaDB documents the function as available from 12.0. | [database-engines](limitations/database-engines.md#mariadb-spatial-validity) |
| `MYSQL-MARIADB-IMMEDIATE-SELF-FK-DELETE` | The affected self-referencing delete while an immediate `NO ACTION` foreign key still references the row. | [database-engines](limitations/database-engines.md#mysql-mariadb-immediate-self-fk-delete) |
| `MYSQL-MARIADB-FILTERED-INDEXES` | A partial or filtered index with a row predicate. Neither engine's `CREATE INDEX` grammar provides a filter predicate. | [database-engines](limitations/database-engines.md#mysql-mariadb-filtered-indexes) |
| `MDB-CORRELATED-DERIVED-TABLE` | A correlated subquery inside the `FROM` clause, including the derived-table boundary needed by the affected nested JSON collection shapes. The supported MariaDB grammar has no LATERAL/APPLY join. | [database-engines](limitations/database-engines.md#mdb-correlated-derived-table) |
| `MDB-JSON-TABLE-SUBDOCUMENT` | Extracting an object or array subdocument into a JSON result column of `JSON_TABLE` for complete owned-graph materialization. | [database-engines](limitations/database-engines.md#mdb-json-table-subdocument) |
| Database-local relational schemas | Independent relational schema namespaces inside one configured MySQL or MariaDB database, including a schema-qualified migrations history table or sequence. | [database-engines](limitations/database-engines.md#database-local-relational-schemas) |
| MariaDB CTE data modification | A CTE directly preceding `UPDATE` or `DELETE` on MariaDB 10.11, 11.4, or 11.8. | [database-engines](limitations/database-engines.md#mariadb-cte-data-modification) |
| MariaDB temporal structural migrations | Preserving native system-versioned history through every add, alter, drop, or rename operation, and mapping generated columns on a system-versioned table. | [database-engines](limitations/database-engines.md#mariadb-temporal-structural-migrations) |
| MySQL emulated-temporal cascade actions | Database-side `Cascade` or `SetNull` foreign-key actions on a MySQL table using the provider's temporal-history emulation. | [database-engines](limitations/database-engines.md#mysql-emulated-temporal-cascade-actions) |

### EF Core

| Limitation | Effect | Details |
| --- | --- | --- |
| Complex types with TPT or TPC mapping | Combining a complex or JSON property with a TPT or TPC entity hierarchy on EF Core 10. | [ef-core](limitations/ef-core.md#complex-types-with-tpt-or-tpc-mapping) |
| Nested complex members in keys or indexes | Using a nested complex member as an entity key or index property on EF Core 10. | [ef-core](limitations/ef-core.md#nested-complex-members-in-keys-or-indexes) |
| Struct elements in complex collections | Persisting a complex collection whose element type is a struct on EF Core 10. | [ef-core](limitations/ef-core.md#struct-elements-in-complex-collections) |
| `EFCORE-28525-BULK-ENTITY-PROJECTION` | `ExecuteDelete` over a grouped entity projection. | [ef-core](limitations/ef-core.md#efcore-28525-bulk-entity-projection) |
| `EFCORE-26753-GROUPING-FIRST-PROPERTY` | Binding an entity key from `GroupBy` followed by `First` in the affected projection. | [ef-core](limitations/ef-core.md#efcore-26753-grouping-first-property) |
| `EFCORE-TPC-NONLEAF-BULK-UPDATE` | `ExecuteUpdate` for a non-leaf TPC entity. EF Core rejects the shape before provider validation. | [ef-core](limitations/ef-core.md#efcore-tpc-nonleaf-bulk-update) |
| `EFCORE-31397` | Applying `Distinct` to a JSON collection-property projection that has no stable framework identifier. | [ef-core](limitations/ef-core.md#efcore-31397) |
| `EFCORE-29287` | `GroupBy`, ordering on a JSON scalar, and `FirstOrDefault` in the affected query shape. | [ef-core](limitations/ef-core.md#efcore-29287) |
| `EFCORE-28733` | Binding a JSON-owned property above the affected `FirstOrDefault` subquery. | [ef-core](limitations/ef-core.md#efcore-28733) |
| `EFCORE-28645` | Backtracking from the affected nested JSON-owned entity to its parent. | [ef-core](limitations/ef-core.md#efcore-28645) |
| `EFCORE-24263` | Preserving a nested JSON collection projection through two query pushdowns. | [ef-core](limitations/ef-core.md#efcore-24263) |
| `EFCORE-29416` | Correct null comparison for a value converter that handles nulls in the affected query. | [ef-core](limitations/ef-core.md#efcore-29416) |
| `EFCORE-29014` | Expanding a navigation through a grouping key after grouping. | [ef-core](limitations/ef-core.md#efcore-29014) |
| `EFCORE-27130` | Correctly binding the affected outer aggregate after an inner grouping is simplified. | [ef-core](limitations/ef-core.md#efcore-27130) |
| `EFCORE-35028` | Retaining every component of the affected nested anonymous join key. | [ef-core](limitations/ef-core.md#efcore-35028) |
| `EFCORE-COMPLEX-COLLECTION-TRACKING` | Tracking every struct, readonly struct, record, and array shape used by complex collections. | [ef-core](limitations/ef-core.md#efcore-complex-collection-tracking) |
| `EFCORE-31411-COMPLEX-COLLECTION-STORE-VALUES` | Exposing complex-collection store values through the affected `EntityEntry` APIs. | [ef-core](limitations/ef-core.md#efcore-31411-complex-collection-store-values) |
| `EFCORE-13890-COMPLEX-CONCURRENCY-VALUES` | Consistently aggregating nested complex members in the affected database-value APIs. | [ef-core](limitations/ef-core.md#efcore-13890-complex-concurrency-values) |
| `EFCORE-35613-TABLE-SPLITTING-COMPLEX-TYPES` | Table splitting with shared complex columns when the model requires shadow complex properties rejected by core validation. | [ef-core](limitations/ef-core.md#efcore-35613-table-splitting-complex-types) |
| `EFCORE-32303-CORRELATED-NAVIGATION-PAGINATION` | Rewriting the affected correlated navigation with pagination to APPLY instead of leaving it in a normal join. | [ef-core](limitations/ef-core.md#efcore-32303-correlated-navigation-pagination) |
| `EFCORE-21332-MANY-TO-MANY-INCLUDE-MERGING` | Merging the affected equivalent many-to-many includes. | [ef-core](limitations/ef-core.md#efcore-21332-many-to-many-include-merging) |
| `EFCORE-32611-JSON-PRIMITIVE-ARRAY-PROJECTION` | Materializing the affected JSON primitive-array projection when the framework reader receives an object token. | [ef-core](limitations/ef-core.md#efcore-32611-json-primitive-array-projection) |
| `EFCORE-15743-RELATIONAL-NULL-JOIN-KEY` | Preserving nullable Boolean join-key semantics when relational null semantics turns the affected key into a two-valued `CASE` expression. | [ef-core](limitations/ef-core.md#efcore-15743-relational-null-join-key) |
| `EFCORE-33378-PRECOMPILED-JSON-SET-OPERATIONS` | Expanding JSON-owned projections across set operations during precompiled-query generation. | [ef-core](limitations/ef-core.md#efcore-33378-precompiled-json-set-operations) |
| `EFCORE-31277-NULLABLE-COLLECTION-DISTINCT` | Distinguishing an empty projected collection from a one-element null collection when every `Distinct` identifier is nullable. | [ef-core](limitations/ef-core.md#efcore-31277-nullable-collection-distinct) |
| `EFCORE-18923-GROUPBY-CLIENT-EVAL-GUARD` | Completing the affected no-client-evaluation `GroupBy` guard without entering an invalid internal collection state. | [ef-core](limitations/ef-core.md#efcore-18923-groupby-client-eval-guard) |
| `EFCORE-16298-INHERITANCE-SET-OPERATIONS` | Set operations between the affected different inheritance projections. EF Core rejects them before provider translation. | [ef-core](limitations/ef-core.md#efcore-16298-inheritance-set-operations) |
| `EFCORE-35613-COMPLEX-TYPE-SHADOW-PROPERTIES` | Shadow properties on complex types in the affected model shapes. EF Core validation rejects the model before SQL generation. | [ef-core](limitations/ef-core.md#efcore-35613-complex-type-shadow-properties) |
| General LINQ window-function API | An EF Core 10 provider-independent strongly typed LINQ API for window partitions, ordering, and frames. | [ef-core](limitations/ef-core.md#general-linq-window-function-api) |
| `StringComparison` overloads in translated queries | Exact .NET `StringComparison` semantics for translated `Equals`, `Contains`, `StartsWith`, and `EndsWith` overloads. | [ef-core](limitations/ef-core.md#stringcomparison-overloads-in-translated-queries) |
| Compiled-query wrappers for raw SQL and temporal roots | Explicit `EF.CompileQuery` or `EF.CompileAsyncQuery` wrappers whose query root is an affected `FromSql` or temporal extension call. | [ef-core](limitations/ef-core.md#compiled-query-wrappers-for-raw-sql-and-temporal-roots) |

### The application

| Limitation | Effect | Details |
| --- | --- | --- |
| Managed database services | Azure Database for MySQL, Amazon Aurora MySQL and other managed services are not covered by their version string; no test runs against one. | [Evidence boundaries](support-and-qualification.md#evidence-boundaries) |
| Server versions outside the platform matrix | The provider rejects them unless the application selects `MySqlServerVersionCompatibilityMode.AllowUnsupported`, which carries no support. | [Platform matrix](support-and-qualification.md#platform-matrix) |
| Raw SQL | SQL that the application passes to a raw SQL API is sent as written; the provider neither checks nor translates it. | [Security design](security/security-design.md#sql-injection-through-values-or-grammar-tokens) |

## Maintenance contract

- An entry is added when a specification test is excluded for an engine or
  EF Core reason, or when a public boundary has no specification test; it
  names the exact unavailable contract, the affected targets, a primary
  source and its retrieval date.
- An entry changes when a supported engine or EF Core patch changes the
  boundary; its source is checked again and the date updated.
- An entry is removed, with its ledger entry and its skipped test, in the
  change that makes the behavior available.
- A gap that the provider could close is a defect, not a limitation, and is
  never listed here.
- Provider workarounds and emulations are supported behavior, not
  limitations.
- Structural `not-applicable` dispositions of the ledger are excluded because
  they are not engine or EF Core limitations.
- [D-021](decisions/D-021-provider-completeness-and-spec-dispositions.md) defines how an
  external limitation is proved and governed.

## Primary sources

The detail documents name the primary sources of every entry:
[database engines](limitations/database-engines.md#source-references) and
[EF Core](limitations/ef-core.md#source-references).
