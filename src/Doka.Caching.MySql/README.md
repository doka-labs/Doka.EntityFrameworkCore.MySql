# Doka.Caching.MySql

Implements `IDistributedCache` and `IBufferDistributedCache` on MySQL and
MariaDB through MySqlConnector, for applications that keep their distributed
cache in a database they already run. It needs neither Entity Framework Core
nor a `DbContext`.

## Installation

The package targets `net10.0` and depends on `MySqlConnector` and on the
`Microsoft.Extensions` packages for caching, dependency injection, logging
and options, which NuGet installs with it. The cache table is created by a deployment with the script
of `MySqlCacheSchema.GetCreateScript`; the cache itself never creates or
changes database objects.

```sh
dotnet add package Doka.Caching.MySql
```

## Usage

```csharp
var services = new ServiceCollection();
services.AddDistributedMySqlCache(options =>
{
    options.ConnectionString = database.ConnectionString;
    options.SchemaName = databaseName;
    options.TableName = tableName;
});
```

The example registers the cache for an existing cache table.

## Documentation

- [Repository README](https://github.com/doka-labs/Doka.EntityFrameworkCore.MySql/blob/main/README.md)
- [Distributed cache](https://github.com/doka-labs/Doka.EntityFrameworkCore.MySql/blob/main/docs/guides/distributed-cache.md)
- [Support and qualification](https://github.com/doka-labs/Doka.EntityFrameworkCore.MySql/blob/main/docs/support-and-qualification.md)
- [API reference](https://doka-labs.github.io/Doka.EntityFrameworkCore.MySql/)

## Feedback and support

Report problems and ideas in the
[issues](https://github.com/doka-labs/Doka.EntityFrameworkCore.MySql/issues); the
[support policy](https://github.com/doka-labs/Doka.EntityFrameworkCore.MySql/blob/main/SUPPORT.md)
describes the channels and what is maintained.

## License

The package is licensed under `MIT`; see
[LICENSE](https://github.com/doka-labs/Doka.EntityFrameworkCore.MySql/blob/main/LICENSE).
