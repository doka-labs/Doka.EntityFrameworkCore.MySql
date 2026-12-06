# Doka.EntityFrameworkCore.MySql

An Entity Framework Core provider for MySQL and MariaDB on MySqlConnector, for
applications that need the EF Core query, change tracking and migration
contracts on current MySQL and MariaDB servers.

## Installation

The package targets `net11.0` and depends on
`Microsoft.EntityFrameworkCore.Relational`, `MySqlConnector` and
`System.IO.Hashing`, which NuGet installs with it.

```sh
dotnet add package Doka.EntityFrameworkCore.MySql
```

## Usage

```csharp
var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
optionsBuilder.UseMySql(database.ConnectionString, database.ServerVersion);
```

The example configures a context with a connection string and the version of
its server.

## Documentation

- [Repository README](https://github.com/doka-labs/Doka.EntityFrameworkCore.MySql/blob/main/README.md)
- [Provider configuration](https://github.com/doka-labs/Doka.EntityFrameworkCore.MySql/blob/main/docs/guides/provider-configuration.md)
- [Migrations](https://github.com/doka-labs/Doka.EntityFrameworkCore.MySql/blob/main/docs/guides/migrations.md)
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
