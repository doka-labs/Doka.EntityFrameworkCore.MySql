# Troubleshooting

The event identifiers are members of `MySqlEventId` in the
[API reference](https://doka-labs.github.io/Doka.EntityFrameworkCore.MySql/).
[Diagnostics and observability](guides/diagnostics-and-observability.md)
describes how to collect the events, and
[Deployment and recovery](runbooks/deployment-and-recovery.md) covers
failures during operation.

## The provider rejects its configuration

**Symptom.** Creating the context options throws an exception about the
provider configuration, and the event `InvalidConfiguration` (1001) is
logged.

**Cause.** The options contradict each other; the most frequent case is more
than one connection path or none.

**Fix.**

1. Configure exactly one of connection string, `DbConnection` and
   `MySqlDataSource`.
2. Read the message of the exception, which names the invalid option, and
   compare it with
   [Connection and server configuration](guides/provider-configuration.md#connection-and-server-configuration).

## The server version is not supported

**Symptom.** Creating the context options throws an exception about the
server version, or the event `UnsupportedServerVersion` (1005) is logged.

**Cause.** The configured server version is outside the
[platform matrix](support-and-qualification.md#platform-matrix). The event is
logged when the application selected
`MySqlServerVersionCompatibilityMode.AllowUnsupported`.

**Fix.**

1. Configure the version of the server that actually runs, as
   `MySqlServerVersion.MySql(...)` or `MySqlServerVersion.MariaDb(...)`.
2. Move the database to a supported line, or accept that the compatibility
   mode carries no support.

## A schema is rejected

**Symptom.** Building the model or generating a migration fails, and the
event `SchemaUnsupported` (1002) is logged.

**Cause.** MySQL and MariaDB have no schemas inside a database; a sequence
schema or a schema of the migrations history table cannot be mapped.

**Fix.**

1. Remove the schema from the sequence or from the migrations history table.
2. Use a table or view schema only to address another database, as
   [Database-local relational schemas](limitations/database-engines.md#database-local-relational-schemas)
   describes.

## A key or index column needs a maximum length

**Symptom.** Building the model fails, and the event
`KeyOrIndexMaxLengthRequired` (1003) is logged.

**Cause.** A text or binary property is part of a key or an index and has no
explicit maximum length; the engines cannot index an unbounded column
completely.

**Fix.**

1. Configure `HasMaxLength` on the property.
2. For a deliberate prefix index, configure the prefix length as
   [Model configuration](guides/provider-configuration.md#model-configuration)
   describes.

## A decimal column gets the default precision

**Symptom.** The warning `ImplicitDecimalPrecisionDefaulted` (1004) is
logged, and the column is created as `decimal(18,2)`.

**Cause.** The `decimal` property has no configured precision and scale.

**Fix.**

1. Configure `HasPrecision(precision, scale)` on the property or the
   `[Precision]` attribute.
2. Generate a migration when an existing column must change.

## Scaffolding skips spatial columns

**Symptom.** Reverse engineering logs
`MissingSpatialPackageDuringScaffolding` (1600), and the generated model
lacks the spatial columns.

**Cause.** The database has spatial columns, and the design-time project does
not reference `Doka.EntityFrameworkCore.MySql.NetTopologySuite`.

**Fix.**

1. Add the package to the project that runs the scaffolding.
2. Run the scaffolding again.

## A spatial index is rejected

**Symptom.** Generating a migration fails, and the event
`InvalidSpatialIndexConfiguration` (1601) is logged.

**Cause.** The spatial index does not have the form the engines accept, for
example it targets more than one column.

**Fix.**

1. Declare the index with `IsSpatial()` on exactly one spatial column.
2. Read the message of the exception for the rule that was violated.

## A spatial member is not translated

**Symptom.** A query fails to translate, and the event
`MissingSpatialTranslation` (1602) is logged.

**Cause.** The NetTopologySuite member or method has no translation on the
configured engine.

**Fix.**

1. Check the member in
   [Query functions](guides/query-functions.md) and in
   [Limitations](limitations.md).
2. Use a translated member, or evaluate the member after the query has
   returned its rows.

## A distance mixes spatial reference systems

**Symptom.** The warning `SpatialSridMismatchDetected` (1603) is logged.

**Cause.** The two arguments of a distance calculation have different SRIDs;
MySQL rejects the statement, and MariaDB calculates a Cartesian distance
without an error.

**Fix.**

1. Store and compare geometries in one SRID.
2. Transform a value to the SRID of the column before the comparison.

## Scaffolding skips a foreign key

**Symptom.** Reverse engineering logs
`ForeignKeyPrincipalTableNotScaffolded` (1403), and a relationship is
missing in the generated model.

**Cause.** The scaffolding filter excludes the table that the foreign key
references.

**Fix.**

1. Add the referenced table to the table filter.
2. Run the scaffolding again.
