# Doka.EntityFrameworkCore.MySql.NetTopologySuite

Maps NetTopologySuite geometry types to the spatial types of MySQL and MariaDB
and translates spatial members and methods in queries of the
[Doka.EntityFrameworkCore.MySql](https://www.nuget.org/packages/Doka.EntityFrameworkCore.MySql)
provider, for applications that store and query spatial data.

## Installation

The package targets `net11.0` and depends on `Doka.EntityFrameworkCore.MySql`
of the same version and on `NetTopologySuite`, which NuGet installs with it.

```sh
dotnet add package Doka.EntityFrameworkCore.MySql.NetTopologySuite
```

## Usage

```csharp
var options = new DbContextOptionsBuilder<SpatialContext>()
    .UseMySql(
        database.ConnectionString,
        database.ServerVersion,
        provider => provider.UseNetTopologySuite())
    .Options;
```

The example enables the spatial mappings on the provider of a context.

## Documentation

- [Repository README](https://github.com/doka-labs/Doka.EntityFrameworkCore.MySql/blob/main/README.md)
- [Provider configuration](https://github.com/doka-labs/Doka.EntityFrameworkCore.MySql/blob/main/docs/guides/provider-configuration.md)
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
