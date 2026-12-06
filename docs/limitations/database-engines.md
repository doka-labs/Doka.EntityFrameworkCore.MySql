# Database engine limitations

This inventory contains only boundaries imposed by the supported MySQL 8.4 /
9.7 and MariaDB 10.11 / 11.4 / 11.8 / 12.3 LTS lines. A provider workaround or
emulation is documented as supported behavior instead of an engine limitation. The
[cross-feature index](../limitations.md) defines the governing zero-gap
contract.

## Engine limitations

The following 15 entries are exact server boundaries from the active
specification disposition ledger.

### `MYSQL-MARIADB-SCALAR-STORED-FUNCTIONS`

- **Unavailable contract:** A stored function that returns a parameterized
  rowset consumable in a `FROM` clause. MySQL and MariaDB stored functions are
  scalar routines.
- **Targets:** Every supported LTS target.
- **Primary sources:** [MySQL 8.4 Stored Routines][mysql-stored-routines],
  [MySQL 9.7 Stored Routines][mysql97-stored-routines],
  [MariaDB Stored Function Overview][mariadb-stored-function-overview], and
  [MariaDB CREATE FUNCTION][mariadb-create-function], retrieved 2026-08-11.

### `MYSQL-MARIADB-TEMPORAL-MICROSECOND-PRECISION`

- **Unavailable contract:** Lossless storage of the seventh fractional-second
  digit from .NET temporal values. Both engines store at most six digits.
- **Targets:** Every supported LTS target.
- **Primary sources:** [MySQL 8.4 Fractional Seconds][mysql-fractional-seconds],
  [MySQL 9.7 Fractional Seconds][mysql97-fractional-seconds], and
  [MariaDB Microseconds][mariadb-microseconds], retrieved 2026-08-11.

### `MYSQL-MARIADB-JSON-DOCUMENT-VALIDATION`

- **Unavailable contract:** Persisting malformed JSON so EF Core can exercise
  malformed-document materialization. The engines validate the value before
  it reaches the materializer.
- **Targets:** Every supported LTS target.
- **Primary sources:** [MySQL 8.4 JSON Data Type][mysql-json],
  [MySQL 9.7 JSON Data Type][mysql97-json], and
  [MariaDB JSON Data Type][mariadb-json], retrieved 2026-08-11.

### `MYSQL-POINT-EMPTY`

- **Unavailable contract:** A native empty `Point` value. MySQL 8.4 / 9.7 reject an
  empty Point, although it permits an empty GeometryCollection.
- **Targets:** MySQL 8.4 and MySQL 9.7.
- **Primary sources:** [MySQL 8.4 Spatial Argument
  Handling][mysql-spatial-arguments] and [MySQL 9.7 Spatial Argument
  Handling][mysql97-spatial-arguments], retrieved 2026-08-11.

### `MYSQL-MARIADB-SPATIAL-ZM-ORDINATES`

- **Unavailable contract:** Lossless native persistence of Z and M ordinates.
  The supported engines persist the XY coordinate pair.
- **Targets:** Every supported LTS target.
- **Primary sources:** [MySQL Geometry Class Hierarchy][mysql-geometry] and
  [MariaDB GEOMETRY_COLUMNS][mariadb-geometry-columns], retrieved 2026-07-29.

### `MYSQL-MARIADB-SPATIAL-NORMALIZE`

- **Unavailable contract:** Server-side NetTopologySuite `Normalize()`
  semantics for an arbitrary geometry.
- **Targets:** Every supported LTS target.
- **Primary sources:** [MySQL 8.4 Spatial Function
  Reference][mysql-spatial-functions], [MySQL 9.7 Spatial Function
  Reference][mysql97-spatial-functions],
  and [MariaDB Geometry Constructors][mariadb-geometry-constructors], retrieved
  2026-08-11.

### `MYSQL-SPATIAL-RELATE`

- **Unavailable contract:** Evaluating an arbitrary DE-9IM pattern through
  `ST_Relate` on MySQL 8.4 / 9.7.
- **Targets:** MySQL 8.4 and MySQL 9.7.
- **Primary sources:** [MySQL 8.4 Spatial Function
  Reference][mysql-spatial-functions] and [MySQL 9.7 Spatial Function
  Reference][mysql97-spatial-functions], retrieved 2026-08-11.

### `MYSQL-MARIADB-SPATIAL-REVERSE`

- **Unavailable contract:** Reversing arbitrary geometry component order with
  server-side NetTopologySuite `Reverse()` semantics.
- **Targets:** Every supported LTS target.
- **Primary sources:** [MySQL 8.4 Spatial Function
  Reference][mysql-spatial-functions], [MySQL 9.7 Spatial Function
  Reference][mysql97-spatial-functions],
  and [MariaDB Geometry Constructors][mariadb-geometry-constructors], retrieved
  2026-08-11.

### `MARIADB-SPATIAL-BUFFER-STRATEGY`

- **Unavailable contract:** Passing the NetTopologySuite quadrant-segment
  buffer strategy to MariaDB `ST_Buffer`; the supported versions accept the
  distance form only.
- **Targets:** MariaDB 10.11, 11.4, 11.8, and 12.3.
- **Primary source:** [MariaDB ST_Buffer][mariadb-buffer], retrieved 2026-07-29.

### `MARIADB-SPATIAL-COLLECT`

- **Unavailable contract:** Server-side `ST_Collect` on the supported MariaDB
  lines. MariaDB documents the function as available from 12.0.
- **Targets:** MariaDB 10.11, 11.4, and 11.8. MariaDB 12.3 executes the
  inherited contract.
- **Primary source:** [MariaDB ST_Collect][mariadb-collect], retrieved 2026-08-11.

### `MARIADB-SPATIAL-VALIDITY`

- **Unavailable contract:** Server-side `ST_IsValid` on the supported MariaDB
  lines. MariaDB documents the function as available from 12.0.
- **Targets:** MariaDB 10.11, 11.4, and 11.8. MariaDB 12.3 executes the
  inherited contract.
- **Primary source:** [MariaDB ST_IsValid][mariadb-is-valid], retrieved 2026-08-11.

### `MYSQL-MARIADB-IMMEDIATE-SELF-FK-DELETE`

- **Unavailable contract:** The affected self-referencing delete while an
  immediate `NO ACTION` foreign key still references the row.
- **Targets:** MySQL 8.4 / 9.7 and MariaDB 10.11 / 11.4. The executable
  MariaDB 11.8 / 12.3 probes pass and are not dispositioned.
- **Primary sources:** [MySQL 8.4 Foreign Keys][mysql-foreign-keys],
  [MySQL 9.7 Foreign Keys][mysql97-foreign-keys], and
  [MariaDB Foreign Keys][mariadb-foreign-keys], retrieved 2026-08-11.

### `MYSQL-MARIADB-FILTERED-INDEXES`

- **Unavailable contract:** A partial or filtered index with a row predicate.
  Neither engine's `CREATE INDEX` grammar provides a filter predicate.
- **Targets:** Every supported LTS target.
- **Primary sources:** [MySQL 8.4 CREATE INDEX][mysql-create-index],
  [MySQL 9.7 CREATE INDEX][mysql97-create-index], and
  [MariaDB CREATE INDEX][mariadb-create-index], retrieved 2026-08-11.

### `MDB-CORRELATED-DERIVED-TABLE`

- **Unavailable contract:** A correlated subquery inside the `FROM` clause,
  including the derived-table boundary needed by the affected nested JSON
  collection shapes. The supported MariaDB grammar has no LATERAL/APPLY join.
- **Targets:** MariaDB 10.11, 11.4, 11.8, and 12.3.
- **Primary sources:** [MariaDB Subquery Limitations][mariadb-subquery-limitations]
  and [MariaDB JOIN Syntax][mariadb-join-syntax], retrieved 2026-07-29.

### `MDB-JSON-TABLE-SUBDOCUMENT`

- **Unavailable contract:** Extracting an object or array subdocument into a
  JSON result column of `JSON_TABLE` for complete owned-graph materialization.
- **Targets:** MariaDB 11.4 and MariaDB 11.8. The executable MariaDB 10.11 and
  12.3 probes pass and are not dispositioned.
- **Primary source:** [MariaDB JSON_TABLE][mariadb-json-table], retrieved
  2026-08-11.

## Public boundaries outside the specification ledger

The specification ledger governs inherited EF Core conformance tests. These
engine boundaries are maintained explicitly because no inherited disposition
represents them.

### Database-local relational schemas

- **Unavailable contract:** Independent relational schema namespaces inside
  one configured MySQL or MariaDB database, including a schema-qualified
  migrations history table or sequence.
- **Provider behavior:** Table and view schema values are preserved as
  database qualifiers for cross-database access. Sequence schemas and a
  non-empty migrations history schema are rejected rather than silently
  treating a database name as a database-local namespace.
- **Targets:** Every supported LTS target.
- **Primary sources:** [MySQL CREATE DATABASE][mysql-schema-database] and
  [MariaDB CREATE DATABASE][mariadb-create-database], retrieved 2026-08-05.
  Both sources define `SCHEMA` as a synonym for `DATABASE`.

## Feature-specific boundaries outside the specification ledger

### MariaDB CTE data modification

- **Unavailable contract:** A CTE directly preceding `UPDATE` or `DELETE` on
  MariaDB 10.11, 11.4, or 11.8.
- **Available contracts:** Read CTEs, including recursive CTEs, remain fully
  supported. MySQL 8.4 / 9.7 and MariaDB 12.3 also support the provider's
  documented CTE data-modification shapes.
- **Responsibility:** The required data-modification grammar is absent from the
  supported MariaDB lines. MariaDB documents CTE-backed `UPDATE` support as a
  later server capability beginning with MariaDB 12.3.
- **Targets:** MariaDB 10.11, 11.4, and 11.8.
- **Primary sources:** [MariaDB common table expressions][mariadb-cte] and
  [MariaDB `UPDATE`][mariadb-update], retrieved 2026-08-11.

### MariaDB temporal structural migrations

- **Unavailable contract:** Preserving native system-versioned history through
  every add, alter, drop, or rename operation, and mapping generated columns
  on a system-versioned table.
- **Available contracts:** The provider supports explicit destructive
  deactivation, schema change, and reactivation when the migration accepts the
  loss of prior history. Safe temporal creation and removal remain supported.
- **Responsibility:** MariaDB documents restricted structural changes for
  system-versioned tables and does not permit generated columns on them. The
  provider rejects unsafe shapes instead of enabling a session-wide history
  override or silently losing history.
- **Targets:** MariaDB 10.11, 11.4, 11.8, and 12.3.
- **Primary sources:** [MariaDB system-versioned
  tables][mariadb-system-versioned-tables], [MariaDB `ALTER
  TABLE`][mariadb-alter-table], and [MariaDB `SET
  STATEMENT`][mariadb-set-statement], retrieved 2026-08-11.

### MySQL emulated-temporal cascade actions

- **Unavailable contract:** Database-side `Cascade` or `SetNull` foreign-key
  actions on a MySQL table using the provider's temporal-history emulation.
- **Available contracts:** Non-cascading referential actions remain supported,
  as do temporal inserts, updates, deletes, queries, and history maintenance.
- **Responsibility:** MySQL does not activate triggers for cascaded foreign-key
  actions. Because the portable MySQL temporal route records history through
  triggers, allowing those actions would silently omit historical versions.
- **Targets:** MySQL 8.4 and MySQL 9.7.
- **Primary sources:** [MySQL 8.4 trigger syntax][mysql-trigger-syntax],
  [MySQL 8.4 stored-program
  restrictions][mysql-stored-program-restrictions], and [MySQL 8.4 foreign-key
  constraints][mysql-foreign-keys], [MySQL 9.7 trigger
  syntax][mysql97-trigger-syntax], [MySQL 9.7 stored-program
  restrictions][mysql97-stored-program-restrictions], and [MySQL 9.7
  foreign-key constraints][mysql97-foreign-keys], retrieved 2026-08-11.

See [Temporal Tables](../guides/temporal-tables.md) and
[Common Table Expressions](../guides/ctes.md) for the complete supported contracts,
executable examples, and migration guidance.

### MariaDB native UUID ordering

All four supported MariaDB lines can use the native `uuid` column type through
the explicit `MySqlGuidFormat.Uuid` model option. MySQL targets reject
it. [MariaDB introduced the type in 10.7](https://mariadb.com/docs/server/reference/data-types/string-data-types/uuid-data-type);
its server storage is 16 bytes and its retrieved representation is UUID text.
Native storage is not the same byte layout as Doka's `Binary16` mapping.
Neither a smaller footprint than `Char36` nor MariaDB's index-oriented storage
order establishes an end-to-end query performance advantage for a particular
workload. The default remains
`Binary16` on every target.

MariaDB compares and orders native `uuid` values by its storage order, not
necessarily by their canonical text. In particular, version-1 UUIDs are
reordered for index storage, so `ORDER BY`, range predicates, and keyset
cursors can produce a different order from `Char36` or Doka's `Binary16`.
MariaDB changed version-6-and-later storage in 10.11.5 and 10.10.6 to avoid
that byte swap; its release notes say older tables remain supported and old
and new representations are compared and converted transparently.
[MariaDB UUID type](https://mariadb.com/docs/server/reference/data-types/string-data-types/uuid-data-type),
[MariaDB 10.11.5 release notes](https://mariadb.com/docs/release-notes/community-server/10.11/10.11.5).
The 10.7 capability gate establishes type availability, not identical ordering
on every later patch. MariaDB also records a version-7 comparison defect in
10.11.5, fixed in 10.11.6; the qualified 10.11 image above is newer.
[MDEV-31926](https://jira.mariadb.org/browse/MDEV-31926).
Recheck ordering and cursor boundaries when changing GUID storage or upgrading
across those server patches.

### Binary16 default metadata

The provider emits and stores a Binary16 Guid default in RFC 4122 byte order on
all six active targets. Catalog text is not a uniform semantic source:

| Targets | Stored 16-byte value | `COLUMN_DEFAULT` / `SHOW CREATE` text |
| --- | --- | --- |
| MySQL 8.4 / 9.7 | Complete | The catalog default is truncated; `SHOW CREATE` retains the complete hexadecimal default |
| MariaDB 10.11 / 11.4 | Complete | Connector-visible catalog and `SHOW CREATE` text do not expose a complete round-trippable hexadecimal literal |
| MariaDB 11.8 / 12.3 | Complete | The complete textual hexadecimal expression is preserved |

This is an engine metadata boundary, not a type-mapping defect. Provider tests
separately verify generated DDL, inserted bytes, catalog representation, and
`SHOW CREATE TABLE` on every target. Consumers performing strict schema
comparison must fail closed where metadata is lossy; they must not rewrite the
correct literal or infer equality from a truncated value.

## Supported features that a removed capability flag does not limit

D-004 removed five unconsumed internal capability flags. It did not remove
the corresponding database or provider features. `EngineProfile` deliberately
contains only version-derived facts that have an active behavior-routing
consumer. A generally supported feature does not need a runtime switch.

### Window functions

Native window functions remain supported. Both supported MySQL lines and all
supported MariaDB lines provide window-function syntax. The provider's
dynamic-offset rewrite emits EF Core's `RowNumberExpression`, and provider
tests exercise that generated `ROW_NUMBER()` shape. The removed flag had no
production consumer and controlled neither path.

From 10.7.0, Doka also exposes a typed `EF.Functions.Window()` API for
partitioning, ordering, frames and calculations; see
[Window Functions](../guides/window-functions.md). The separate framework boundary is
the absence of a provider-independent window API in EF Core 10, rather than
the absence of a Doka window API. Raw SQL remains available for native forms
outside the documented typed contract.

Primary sources, retrieved 2026-08-11:

- [MySQL 8.4 Window Function Descriptions][mysql-window-functions]
- [MySQL 9.7 Window Function Descriptions][mysql97-window-functions]
- [MariaDB Window Functions Overview][mariadb-window-functions]
- [dotnet/efcore window-function API epic][efcore-window-functions]

### `datetime(6)`

Fractional-second temporal mappings remain supported. MySQL and MariaDB accept
fractional-second precision from zero through six digits. The removed flag was
always true for the supported targets and had no behavior-routing consumer.
The provider accepts omitted precision and explicit values from zero through
six. Higher, negative, empty, non-numeric, or otherwise malformed precision
facets are rejected while the model/type mapping is built, before database I/O.
This applies consistently to `DateTime`, `TimeOnly`, and `TimeSpan`, including
explicit `datetime(...)`, `timestamp(...)`, and `time(...)` store types. The
distinct seven-digit .NET precision boundary is documented in the engine
limitations inventory below.

MySQL-family `TIME` values are additionally limited to the signed range
`-838:59:59` through `838:59:59`. Doka validates that range for relational
literals and parameter-collection JSON transport, including application
conversions to `TimeSpan`, so the server cannot silently saturate an
out-of-range comparison value. JSON document persistence retains EF Core's
unrestricted `TimeSpan` representation because it does not cast through a
MySQL-family `TIME` value.

Primary sources, reverified 2026-09-19:

- [MySQL 8.4 Fractional Seconds in Time Values][mysql-fractional-seconds]
- [MySQL 9.7 Fractional Seconds in Time Values][mysql97-fractional-seconds]
- [MariaDB Microseconds in MariaDB][mariadb-microseconds]
- [EF Core precision and scale](https://learn.microsoft.com/en-us/ef/core/modeling/entity-properties#precision-and-scale)

### Generated invisible primary keys

MySQL generated invisible primary keys are server automation controlled by
`sql_generate_invisible_primary_key`. They are not an EF Core translation or
provider capability boundary. The provider does not advertise this MySQL-only
server setting as a portable model-building feature. Removing the diagnostic
flag did not disable the MySQL server behavior.

Primary sources, retrieved 2026-08-11:

- [MySQL 8.4 Generated Invisible Primary Keys][mysql-gipk]
- [MySQL 9.7 Generated Invisible Primary Keys][mysql97-gipk]

### `INTERSECT` and `EXCEPT`

Relational set operations remain supported on all supported targets. MySQL 8.4
and 9.7 document `INTERSECT` and `EXCEPT`, and MariaDB has supported
`INTERSECT` since 10.3. The provider uses EF Core's relational set-operation SQL
tree; no version-routing flag is required for the supported version floor.

Primary sources, retrieved 2026-08-11:

- [MySQL 8.4 Set Operations][mysql-set-operations]
- [MySQL 9.7 Set Operations][mysql97-set-operations]
- [MariaDB INTERSECT][mariadb-intersect]
- [MariaDB EXCEPT][mariadb-except]

### Full-text indexes and search

Full-text indexes and provider full-text query translation remain supported.
Both engines expose FULLTEXT indexes. The removed flag did not gate migrations,
scaffolding, or query translation and therefore represented dead metadata.

Primary sources, retrieved 2026-08-11:

- [MySQL 8.4 Full-Text Search Functions][mysql-full-text]
- [MySQL 9.7 Full-Text Search Functions][mysql97-full-text]
- [MariaDB Full-Text Index Overview][mariadb-full-text]

## Source references

[mariadb-alter-table]: https://mariadb.com/docs/server/reference/sql-statements/data-definition/alter/alter-table
[mariadb-buffer]: https://mariadb.com/docs/server/reference/sql-statements/geometry-constructors/geometry-constructors/st_buffer
[mariadb-collect]: https://mariadb.com/docs/server/reference/sql-statements/geometry-constructors/miscellaneous-gis-functions/st_collect
[mariadb-create-database]: https://mariadb.com/docs/server/reference/sql-statements/data-definition/create/create-database
[mariadb-create-function]: https://mariadb.com/docs/server/reference/sql-statements/data-definition/create/create-function
[mariadb-create-index]: https://mariadb.com/docs/server/reference/sql-statements/data-definition/create/create-index
[mariadb-cte]: https://mariadb.com/docs/server/reference/sql-statements/data-manipulation/selecting-data/common-table-expressions/with
[mariadb-foreign-keys]: https://mariadb.com/docs/server/ha-and-performance/optimization-and-tuning/optimization-and-indexes/foreign-keys
[mariadb-geometry-columns]: https://mariadb.com/docs/server/reference/system-tables/information-schema/information-schema-tables/information-schema-geometry_columns-table
[mariadb-geometry-constructors]: https://mariadb.com/docs/server/reference/sql-statements/geometry-constructors
[mariadb-is-valid]: https://mariadb.com/docs/server/reference/sql-statements/geometry-constructors/miscellaneous-gis-functions/st_isvalid
[mariadb-join-syntax]: https://mariadb.com/docs/server/reference/sql-statements/data-manipulation/selecting-data/joins/join-syntax
[mariadb-json]: https://mariadb.com/docs/server/reference/data-types/string-data-types/json
[mariadb-json-table]: https://mariadb.com/docs/server/reference/sql-functions/special-functions/json-functions/json_table
[mariadb-microseconds]: https://mariadb.com/docs/server/reference/sql-functions/date-time-functions/microseconds-in-mariadb
[mariadb-set-statement]: https://mariadb.com/docs/server/reference/sql-statements/administrative-sql-statements/set-commands/set-statement
[mariadb-stored-function-overview]: https://mariadb.com/docs/server/server-usage/stored-routines/stored-functions/stored-function-overview
[mariadb-subquery-limitations]: https://mariadb.com/docs/server/reference/sql-statements/data-manipulation/selecting-data/subqueries/subquery-limitations
[mariadb-system-versioned-tables]: https://mariadb.com/docs/server/reference/sql-structure/temporal-tables/system-versioned-tables
[mariadb-update]: https://mariadb.com/docs/server/reference/sql-statements/data-manipulation/changing-deleting-data/update
[mysql-create-index]: https://dev.mysql.com/doc/refman/8.4/en/create-index.html
[mysql-foreign-keys]: https://dev.mysql.com/doc/refman/8.4/en/create-table-foreign-keys.html
[mysql-fractional-seconds]: https://dev.mysql.com/doc/refman/8.4/en/fractional-seconds.html
[mysql-geometry]: https://dev.mysql.com/doc/refman/8.4/en/gis-class-geometry.html
[mysql-json]: https://dev.mysql.com/doc/refman/8.4/en/json.html
[mysql-schema-database]: https://dev.mysql.com/doc/refman/8.4/en/create-database.html
[mysql-spatial-arguments]: https://dev.mysql.com/doc/refman/8.4/en/spatial-function-argument-handling.html
[mysql-spatial-functions]: https://dev.mysql.com/doc/refman/8.4/en/spatial-function-reference.html
[mysql-stored-program-restrictions]: https://dev.mysql.com/doc/refman/8.4/en/stored-program-restrictions.html
[mysql-stored-routines]: https://dev.mysql.com/doc/refman/8.4/en/stored-routines-syntax.html
[mysql-trigger-syntax]: https://dev.mysql.com/doc/refman/8.4/en/trigger-syntax.html
[mysql97-create-index]: https://dev.mysql.com/doc/refman/9.7/en/create-index.html
[mysql97-foreign-keys]: https://dev.mysql.com/doc/refman/9.7/en/create-table-foreign-keys.html
[mysql97-fractional-seconds]: https://dev.mysql.com/doc/refman/9.7/en/fractional-seconds.html
[mysql97-json]: https://dev.mysql.com/doc/refman/9.7/en/json.html
[mysql97-spatial-arguments]: https://dev.mysql.com/doc/refman/9.7/en/spatial-function-argument-handling.html
[mysql97-spatial-functions]: https://dev.mysql.com/doc/refman/9.7/en/spatial-function-reference.html
[mysql97-stored-program-restrictions]: https://dev.mysql.com/doc/refman/9.7/en/stored-program-restrictions.html
[mysql97-stored-routines]: https://dev.mysql.com/doc/refman/9.7/en/stored-routines-syntax.html
[mysql97-trigger-syntax]: https://dev.mysql.com/doc/refman/9.7/en/trigger-syntax.html
[efcore-window-functions]: https://github.com/dotnet/efcore/issues/12747
[mariadb-except]: https://mariadb.com/docs/server/reference/sql-statements/data-manipulation/selecting-data/joins-subqueries/except
[mariadb-full-text]: https://mariadb.com/docs/server/ha-and-performance/optimization-and-tuning/optimization-and-indexes/full-text-indexes/full-text-index-overview
[mariadb-intersect]: https://mariadb.com/docs/server/reference/sql-statements/data-manipulation/selecting-data/joins-subqueries/intersect
[mariadb-window-functions]: https://mariadb.com/docs/server/reference/sql-functions/special-functions/window-functions/window-functions-overview
[mysql-full-text]: https://dev.mysql.com/doc/refman/8.4/en/fulltext-search.html
[mysql-gipk]: https://dev.mysql.com/doc/refman/8.4/en/create-table-gipks.html
[mysql-set-operations]: https://dev.mysql.com/doc/refman/8.4/en/set-operations.html
[mysql-window-functions]: https://dev.mysql.com/doc/refman/8.4/en/window-functions.html
[mysql97-full-text]: https://dev.mysql.com/doc/refman/9.7/en/fulltext-search.html
[mysql97-gipk]: https://dev.mysql.com/doc/refman/9.7/en/create-table-gipks.html
[mysql97-set-operations]: https://dev.mysql.com/doc/refman/9.7/en/set-operations.html
[mysql97-window-functions]: https://dev.mysql.com/doc/refman/9.7/en/window-functions.html
