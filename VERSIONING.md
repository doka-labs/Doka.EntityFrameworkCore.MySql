# Versioning

## Public API

The public API of Doka.EntityFrameworkCore.MySql is:

- every element listed in `PublicAPI.Shipped.txt` of the three projects under
  `src/`, with the behavior its XML documentation describes;
- the event identifiers in `MySqlEventId` and the event of the cache;
- the names of activities and metrics and their tags, as
  `tests/Doka.EntityFrameworkCore.MySql.Tests/Diagnostics/observability-contract.json` lists them;
- the SQL data types and schema objects that the provider maps a model to,
  the format of the migration lock, and the table that the script of
  `MySqlCacheSchema` creates.

Not part of the public API are `internal` types, also those that a package
makes visible to another package of this repository with
`InternalsVisibleTo`, the exact text of generated SQL, and the texts of error
and log messages. An application that reacts to a failure checks the
exception type or the event identifier, not a message.

## Semantic versioning

Versions follow [Semantic Versioning 2.0.0](https://semver.org/spec/v2.0.0.html):

- a major version changes the public API incompatibly, or moves to the next
  major version of .NET and EF Core;
- a minor version adds to the public API compatibly or deprecates an element;
- a patch version fixes behavior that contradicts the documentation, without
  changing the public API.

## Pre-releases

A pre-release carries the suffix `-rc.N`, for example `12.0.0-rc.1`. A
pre-release is not stable: its public API and behavior can change until the
stable version of the same number.

## Breaking changes

Each of these is a breaking change and needs a new major version:

- **Source:** code that compiled no longer compiles, for example a removed
  overload.
- **Binary:** an application built against the earlier version no longer runs
  without a rebuild, for example a changed return type.
- **Behavior:** the same call gives another result, for example another
  default column type for a property that had none configured.

Single changes are classified by the
[.NET rules for library changes](https://learn.microsoft.com/dotnet/core/compatibility/library-change-rules).

## Deprecation

An element is deprecated in a minor version with `ObsoleteAttribute` and a
message that names its replacement, listed under `Deprecated` in the
changelog, and removed no earlier than the next major version.

## Public API change detection

`Microsoft.CodeAnalysis.PublicApiAnalyzers` compares every build with
`PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt`; a public element missing
from them fails the build, so every change of the public API is visible in a
pull request. Package validation (`EnablePackageValidation`) runs at pack
time and compares each package with the last stable version of its release
line on nuget.org.

## Package versions

The three packages are released together with the same version. Their major
version is the major version of .NET and EF Core they target: `11.x` targets
.NET 11 and EF Core 11, `10.x` targets .NET 10 and EF Core 10.
`Doka.EntityFrameworkCore.MySql.NetTopologySuite` uses internals of
`Doka.EntityFrameworkCore.MySql` and therefore depends on exactly the provider
version of the same release, for example `[11.0.1]`. `Doka.Caching.MySql`
depends on neither of the two.
