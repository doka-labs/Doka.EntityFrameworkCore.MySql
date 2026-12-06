# Security policy

Reporting channels, response targets, and disclosure follow the [Doka Labs security policy](https://github.com/doka-labs/.github/blob/main/SECURITY.md). This file adds what applies to Doka.EntityFrameworkCore.MySql only.

## System and scope

The policy covers the three shipped packages:
`Doka.EntityFrameworkCore.MySql`, an Entity Framework Core provider for
MySQL and MariaDB; `Doka.EntityFrameworkCore.MySql.NetTopologySuite`, its
spatial extension; and `Doka.Caching.MySql`, a distributed cache on MySQL
and MariaDB that does not depend on EF Core. They are libraries inside the
process of an application, not a hosted service; authentication,
authorization, tenant isolation and network policy belong to the application.

## Threat model and trust boundaries

- [Application and EF Core to provider](docs/security/security-design.md#application-and-ef-core-to-provider)
- [Provider and connector to database server](docs/security/security-design.md#provider-and-connector-to-database-server)
- [Reverse engineering to generated source](docs/security/security-design.md#reverse-engineering-to-generated-source)
- [Provider to telemetry exporters](docs/security/security-design.md#provider-to-telemetry-exporters)
- [Repository to build and release workflows](docs/security/security-design.md#repository-to-build-and-release-workflows)

## Security invariants

1. Ordinary query and entity values remain parameterized
   ([assurance case](docs/security/security-design.md#values-stay-parameters)).
2. Identifiers and literals use the encoder of their syntactic context
   ([assurance case](docs/security/security-design.md#identifiers-and-literals-use-their-own-encoders)).
3. SQL grammar tokens that cannot be parameters pass bounded validation
   before SQL is emitted
   ([assurance case](docs/security/security-design.md#grammar-tokens-are-validated)).
4. Hostile database metadata cannot become executable SQL or generated source
   ([assurance case](docs/security/security-design.md#database-metadata-does-not-become-executable-source)).
5. Provider telemetry excludes credentials, SQL, raw database and object
   names, exception messages, stack traces and exception objects
   ([assurance case](docs/security/security-design.md#provider-telemetry-carries-no-sensitive-payload)).
6. Cache telemetry excludes cache keys, values and connection strings, and
   cache operations keep their expiration, cancellation and buffer-ownership
   boundaries
   ([assurance case](docs/security/security-design.md#cache-telemetry-and-boundaries-hold)).
7. Retry, cancellation, connection, transaction and migration-lock behavior
   cannot silently duplicate unsafe operations or leak invalid state
   ([assurance case](docs/security/security-design.md#failures-do-not-repeat-or-leak-work)).
8. CI and release evidence remains bound to the source revision it represents
   ([assurance case](docs/security/security-design.md#release-evidence-belongs-to-the-released-bytes)).

## Reportable findings and severity context

Severity uses the qualitative scale of the
[CVSS specification](https://www.first.org/cvss/specification-document).

| Finding | Severity | Reason |
| --- | --- | --- |
| Code execution in an application or a build from ordinary runtime input or database metadata without a separate trusted decision | Critical | the library would execute what it must treat as data |
| A release channel compromise that can replace packages or attestations | Critical | every application that updates would receive the replacement |
| SQL injection from ordinary parameterized query or entity values | High | data of the application principal can be read or changed |
| A grammar token, identifier, literal or path that leaves its syntactic context from ordinary application data | High | the same effect as SQL injection through another syntax |
| Provider or cache telemetry that exposes credentials or key material | High | exporters have wider access than the database |
| Retry or lock behavior that repeats destructive operations under normal failure handling | High | data or schema is changed twice without an error |
| Injection through developer-controlled metadata that bypasses the review of migrations or generated code | Medium | a trusted author is needed, but the review boundary fails |
| Telemetry that exposes SQL, database names, cache keys or customer identifiers without credentials | Medium | access to data widens to the recipients of telemetry |
| Unbounded parsing, allocation, recursion or retry from ordinary application data or database results | Medium | availability of the application |
| A hardening gap limited to local tooling, test fixtures or unusual operator configuration | Low | no effect under the default configuration |

## Exclusions and ownership

| Not a vulnerability of this repository | Owner |
| --- | --- |
| SQL that the application passes to a raw SQL API | the application |
| Authentication, authorization and tenant isolation errors | the application |
| Plaintext transport, over-privileged database accounts and network policy | the operator |
| Protection of credentials, certificates, database servers and telemetry backends | the operator |
| Reverse-engineered code or migrations that run without review | the developer |
| Sensitive-data logging of EF Core and diagnostics of MySqlConnector that the application enables | the application |
| Vulnerabilities in `Microsoft.EntityFrameworkCore.*` | Microsoft, through the [MSRC Researcher Portal](https://msrc.microsoft.com/report) |
| Vulnerabilities in MySqlConnector | the [MySqlConnector project](https://github.com/mysql-net/MySqlConnector/security/advisories) |
| Vulnerabilities in NetTopologySuite | the [NetTopologySuite project](https://github.com/NetTopologySuite/NetTopologySuite/security/advisories) |
| Vulnerabilities in the MySQL or MariaDB server | the vendor of the server |
| Browser threats such as XSS and CSRF that provider output does not create | the application |

## Limitations and compensating controls

- The provider cannot check raw SQL; the analyzer warning `EF1002` of EF Core
  marks interpolated raw SQL in the code of the application.
- An unknown commit outcome cannot be resolved by the library; it ends the
  operation, and the application decides with its own idempotency rule.
- Generated source of a hostile database is syntactically safe, not
  trustworthy; the review of the developer is the control.
- A single maintainer releases; the signed tag, the environment approval and
  the attestations make every step verifiable afterwards.

## Supported versions

Which versions receive security fixes is stated in
[Support and qualification](docs/support-and-qualification.md#maintenance).
