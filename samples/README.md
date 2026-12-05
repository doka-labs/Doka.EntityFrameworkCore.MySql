# Samples

## Prerequisites

- The .NET SDK that `global.json` pins.
- Docker, for the database services of `docker/compose.yml`.

Start a service from the repository root; the default of the samples is
`mysql84` on port `33068`:

```sh
docker compose -f docker/compose.yml up -d --wait mysql84
```

Another service is selected with `DOKA_EXAMPLE_DATABASE_TARGET`, one of
`mysql84`, `mysql97`, `mariadb1011`, `mariadb114`, `mariadb118` and
`mariadb123`; `DOKA_EXAMPLE_CONNECTION_STRING` supplies another endpoint.
Every sample replaces the database name of the connection with its own name
before it creates or deletes data. [Database images](../docker/README.md)
lists the services and how to stop them.

The integration tests start every sample that needs a database service
against each engine line; `SampleExecutionTests` lists them. For one engine
line:

```sh
dotnet build tests/Doka.EntityFrameworkCore.MySql.Integration.Tests --configuration Release
./eng/testing/test-integration.sh mysql84 artifacts/integration/mysql84
```

The tests start their own server on a free port and remove it when they end.

## Example catalog

| Sample | Shows | Needs | Run |
| --- | --- | --- | --- |
| [GettingStarted](GettingStarted/README.md) | Minimal provider configuration and CRUD round-trip | a database service | `dotnet run --project samples/GettingStarted/GettingStarted.csproj` |
| [DistributedCache](DistributedCache/README.md) | Cache table deployment, registration and the standard cache contract | a database service | `dotnet run --project samples/DistributedCache/DistributedCache.csproj` |
| [CrudOperations](CrudOperations/README.md) | Create, filter, paginate, update, and delete | a database service | `dotnet run --project samples/CrudOperations/CrudOperations.csproj` |
| [Relationships](Relationships/README.md) | One-to-many, many-to-many, self-reference, and eager loading | a database service | `dotnet run --project samples/Relationships/Relationships.csproj` |
| [InheritancePatterns](InheritancePatterns/README.md) | TPH inheritance and owned entities | a database service | `dotnet run --project samples/InheritancePatterns/InheritancePatterns.csproj` |
| [RetryAndResilience](RetryAndResilience/README.md) | Retry policy configuration | nothing; it only configures a context | `dotnet run --project samples/RetryAndResilience/RetryAndResilience.csproj` |
| [BulkOperations](BulkOperations/README.md) | Batching, `ExecuteUpdate`, and `ExecuteDelete` | a database service | `dotnet run --project samples/BulkOperations/BulkOperations.csproj` |
| [CharSetAndCollation](CharSetAndCollation/README.md) | Character sets, collations, storage engine, and index prefix | a database service | `dotnet run --project samples/CharSetAndCollation/CharSetAndCollation.csproj` |
| [DockerIntegration](DockerIntegration/README.md) | Container connectivity, server readback, and provider round-trip | a database service | `dotnet run --project samples/DockerIntegration/DockerIntegration.csproj` |
| [GeneratedColumns](GeneratedColumns/README.md) | Stored and virtual generated columns | a database service | `dotnet run --project samples/GeneratedColumns/GeneratedColumns.csproj` |
| [GuidFormats](GuidFormats/README.md) | Binary and legacy textual GUID storage | a database service | `dotnet run --project samples/GuidFormats/GuidFormats.csproj` |
| [JsonColumns](JsonColumns/README.md) | `JsonObject` round-trip and server-side JSON functions | a database service | `dotnet run --project samples/JsonColumns/JsonColumns.csproj` |
| [MultiTenancy](MultiTenancy/README.md) | Tenant query filters, write ownership, and tenant-local uniqueness | a database service | `dotnet run --project samples/MultiTenancy/MultiTenancy.csproj` |
| [PerformanceBestPractices](PerformanceBestPractices/README.md) | Batching, projection, no-tracking, and compiled hot queries | a database service | `dotnet run --project samples/PerformanceBestPractices/PerformanceBestPractices.csproj` |
| [SpatialQueries](SpatialQueries/README.md) | NTS activation, SRID, spatial index, and spherical distance | a database service | `dotnet run --project samples/SpatialQueries/SpatialQueries.csproj` |
| [MigrationsWorkflow](MigrationsWorkflow/README.md) | Script, bundle, apply, and rollback-oriented migration workflow | a database service and the `dotnet-ef` tool of the tool manifest | `dotnet run --project samples/MigrationsWorkflow/MigrationsWorkflow.csproj` |
| [TemporalTablesAndCtes](TemporalTablesAndCtes/README.md) | Portable temporal history and parameterized recursive CTE composition | a database service | `dotnet run --project samples/TemporalTablesAndCtes/TemporalTablesAndCtes.csproj` |
| [Doka.EntityFrameworkCore.MySql.HostExamples](Doka.EntityFrameworkCore.MySql.HostExamples/README.md) | Generic Host, OpenTelemetry, and Serilog integration | a database service | `dotnet run --project samples/Doka.EntityFrameworkCore.MySql.HostExamples/Doka.EntityFrameworkCore.MySql.HostExamples.csproj` |
