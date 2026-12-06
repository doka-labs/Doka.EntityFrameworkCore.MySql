# Security design

## Security objectives

1. Values an application passes to queries and updates never change the
   grammar of the SQL the provider generates.
2. Metadata read from a database never becomes executable SQL or C# source
   without a review by a developer.
3. Telemetry of the provider and the cache gives its recipients no access to
   credentials, SQL, data or object names.
4. A failure never repeats a write or a schema change silently and never
   returns a connection in an invalid state to its pool.
5. A released package is the package that the qualified commit produced.

## Assets

- Confidentiality and integrity of the data that the database principal of
  the application can reach.
- Integrity of generated SQL, migrations, reverse-engineered models and
  generated C# source.
- Availability and single execution of transactions, retries, migration locks
  and connection lifecycle operations.
- Confidentiality of connection credentials, SQL, parameter values, database
  names, object names, cache keys, cache values and exception payloads at the
  telemetry boundary.
- Integrity of source, dependencies, packages, SBOMs and attestations of a
  release.

## Trust boundaries

```mermaid
flowchart LR
    accTitle: Trust boundaries
    accDescr: The application and EF Core pass configuration, models, queries and values to the provider and the cache. Both send commands through MySqlConnector to the database server and receive results and metadata. The provider turns database metadata into generated source at design time. Provider and cache emit telemetry to exporters the application selects. The repository passes source to the build and release workflows, which publish packages.
    Application["Application and EF Core"] --> Provider["Provider and cache"]
    Provider --> Server["MySqlConnector and database server"]
    Server --> Provider
    Provider --> Source["Generated source"]
    Provider --> Telemetry["Telemetry exporters"]
    Repository["Repository"] --> Automation["Build and release workflows"]
    Automation --> Packages["Packages on nuget.org"]
```

### Application and EF Core to provider

Configuration, model metadata, LINQ expression trees, entity state, migration
operations, connection strings, `DbConnection` and `MySqlDataSource` values,
cache keys and cache values cross this boundary. Query and entity values can
be attacker-controlled; model and migration metadata are normally written by
developers. Raw SQL APIs such as `FromSqlRaw`, `ExecuteSqlRaw` and the
migration `SqlOperation` hand the ownership of the SQL to the application.

### Provider and connector to database server

Generated commands cross to MySqlConnector and to a server under the identity
the operator selected; values, results and metadata come back. The provider
does not broaden the privileges of that identity and does not weaken the
security options of the connector. A compromised
or untrusted server can return adversarial values and metadata.

### Reverse engineering to generated source

Names, comments, defaults, computed expressions and constraints of a database
cross a design-time boundary into C# identifiers and string literals.

### Provider to telemetry exporters

Logs, traces and metrics cross to exporters the application selects, which
can have wider access and longer retention than the database.
[`observability-contract.json`](../../tests/Doka.EntityFrameworkCore.MySql.Tests/Diagnostics/observability-contract.json)
lists every field.

### Repository to build and release workflows

Repository content crosses into build tools, package restore and GitHub
Actions. Contributors of a pull request can change scripts and project
files that the CI runs.

## Threats and controls

### SQL injection through values or grammar tokens

**Threat.** A value of a query or an entity, or a charset, collation or
storage engine name, changes the grammar of a generated statement.

**Controls.** Query translation and update commands keep values as
parameters or encode them with the literal encoder of their relational type
mapping. Charsets, storage engines and collations pass one ASCII grammar-token
validator before SQL is emitted. `GET_LOCK` and `RELEASE_LOCK` values are
parameters. The [query functions guide](../guides/query-functions.md)
describes the translations.

**Residual risk.** SQL that the application passes to a raw SQL API is not
checked.

### Injection through identifiers, literals and paths

**Threat.** An identifier, a string literal, a JSON path or a spatial value
leaves its syntactic context.

**Controls.** Identifiers pass the central backtick delimiting and escaping
helper; SQL literals come from relational type mappings; JSON and spatial
paths use their own escaping rules, not generic string replacement.

**Residual risk.** An identifier that a developer configures is delimited,
not validated against the schema of the application.

### Hostile database metadata in generated source

**Threat.** A database with crafted names, comments or defaults produces
executable C# or migration SQL during reverse engineering.

**Controls.** Catalog filters are parameters; metadata becomes a C#
identifier only through the identifier generation of EF Core and a C# string
only through its literal encoder; the provider executes no comment, default
or expression of the database while scaffolding. Missing objects and
unsupported metadata produce bounded diagnostics without raw names.

**Residual risk.** Generated code is correct C# of a hostile model; whether
the model is wanted is decided by the review of the developer.

### Sensitive data in telemetry

**Threat.** Credentials, SQL, parameter values, database or object names,
cache keys or cache values reach logs, traces or metrics.

**Controls.** Provider telemetry uses central event identifiers, bounded
reason vocabularies, opaque scope identifiers and fixed metric tags; message
templates carry no exception payload. The cache logs neither keys nor values
nor connection strings. The
[diagnostics guide](../guides/diagnostics-and-observability.md) describes the
events.

**Residual risk.** Sensitive-data logging of EF Core and the diagnostics of
MySqlConnector are separate opt-in sources that the application controls.

### Repeated or leaked work after a failure

**Threat.** A retry, a cancellation, a pool reset, a failover or an unknown
commit outcome repeats a write, lets two migrators run at once, or keeps a
lock or a session state.

**Controls.** Only classified transient errors are retried; cancellation and
timeout are not transient by default; an unknown commit outcome ends the
operation. Transactions use savepoints, and migration commands are structured
so that their cleanup always runs. Exactly one
connection path is active, and the process-wide HiLo state is keyed by
protocol, endpoint, database and user and holds no password. The migration lock is scoped to the database, bounded in length,
and held on a dedicated non-pooled connection with serialized lifecycle
operations. The
[resilience guide](../guides/resilience-and-topology.md) describes the
behavior.

**Residual risk.** A statement that is not idempotent and runs outside a
transaction can be applied once before a connection loss hides its result.

### Resource exhaustion through database results

**Threat.** Deeply nested spatial values or many distinct server versions
exhaust the stack or the memory of the application.

**Controls.** Spatial WKT and WKB pass one iterative guard before the
recursive parser of NetTopologySuite; it allows at most 256 structural parser
frames and rejects deeper input without repeating the payload. Process-wide
caches have fixed sizes; the cache of engine-version profiles holds at most
128 entries.

**Residual risk.** The size of a result set and of a single value is bounded
by the query and by server and driver settings, not by the provider.

### Substituted release artifacts

**Threat.** A changed dependency, action, image, tag or package replaces what
the qualified commit produced.

**Controls.** Dependencies are pinned centrally with lockfiles and audited;
actions and database images are referenced by digest; workflows of pull
requests have read-only permissions and no release credential. A release is
qualified, attested, tagged with a signed tag, approved and read back as the
[release process](../release-process.md) describes.

**Residual risk.** The trust in GitHub, nuget.org and the signing key of the
maintainer remains; [Verify a release](release-verification.md) lets a user
check a release independently.

## Abuse cases

- A request parameter with SQL syntax is used in a LINQ predicate
  ([SQL injection through values or grammar tokens](#sql-injection-through-values-or-grammar-tokens)).
- A tenant-supplied collation name is passed to a collation function
  ([SQL injection through values or grammar tokens](#sql-injection-through-values-or-grammar-tokens)).
- A JSON path built from user input addresses another document member
  ([Injection through identifiers, literals and paths](#injection-through-identifiers-literals-and-paths)).
- A database with a column comment that closes a C# string is scaffolded
  ([Hostile database metadata in generated source](#hostile-database-metadata-in-generated-source)).
- An operator with access to logs only reads connection credentials or
  customer identifiers from them
  ([Sensitive data in telemetry](#sensitive-data-in-telemetry)).
- A connection drops between commit and acknowledgment, and a retry applies
  the write again
  ([Repeated or leaked work after a failure](#repeated-or-leaked-work-after-a-failure)).
- A killed migrator leaves a lock that blocks or admits another migrator
  ([Repeated or leaked work after a failure](#repeated-or-leaked-work-after-a-failure)).
- A stored geometry with thousands of nested collections is read
  ([Resource exhaustion through database results](#resource-exhaustion-through-database-results)).
- A moved tag or a replaced draft asset is published under a qualified
  version
  ([Substituted release artifacts](#substituted-release-artifacts)).

## Assurance cases

### Values stay parameters

**Claim.** Ordinary query and entity values remain parameterized.

**Argument.** EF Core query translation and modification commands keep data
as SQL parameters, and the translators of the provider create parameter
expressions for values; raw SQL APIs are an explicit boundary that the
application owns.
The design counters SQL injection, unsafe string concatenation and
accidental client evaluation of a predicate.

**Evidence.** The
[query translation tests](../../tests/Doka.EntityFrameworkCore.MySql.Functional.Tests/Query/MySqlQueryTranslationCoverageTests.cs)
and the
[live query tests](../../tests/Doka.EntityFrameworkCore.MySql.Integration.Tests/Query/MySqlQueryTranslationIntegrationTests.Strings.cs)
run accepted and hostile values.

**Assumptions.** The application does not build raw SQL from untrusted
input.

### Identifiers and literals use their own encoders

**Claim.** Identifiers and literals use the encoder of their syntactic
context.

**Argument.** Identifier delimiting, SQL literals, JSON and spatial paths and
generated C# strings are different languages; each value is encoded by the
component that owns its target syntax.
The design counters identifier injection, malformed string literals,
JSON-path injection, source-code injection and double encoding.

**Evidence.** Tests with regular and hostile input cover
[column defaults](../../tests/Doka.EntityFrameworkCore.MySql.Functional.Tests/Migrations/MySqlColumnDefaultSqlGenerationTests.cs),
[GUID formats](../../tests/Doka.EntityFrameworkCore.MySql.Functional.Tests/Storage/MySqlGuidFormatTests.cs),
[JSON literals](../../tests/Doka.EntityFrameworkCore.MySql.Tests/Storage/MySqlJsonLiteralEscapeTests.cs) and
[spatial input](../../tests/Doka.EntityFrameworkCore.MySql.Tests/Spatial/MySqlSpatialInputGuardTests.cs).

**Assumptions.** The server uses a SQL mode in which the backtick delimits
identifiers, which every supported engine does.

### Grammar tokens are validated

**Claim.** SQL grammar tokens that cannot be parameters pass bounded
validation before SQL is emitted.

**Argument.** Charset, collation and storage engine names reach SQL only
through one validator that accepts a bounded ASCII vocabulary.
The design counters grammar-token smuggling.

**Evidence.** The
[SQL token tests](../../tests/Doka.EntityFrameworkCore.MySql.Tests/Storage/MySqlSqlTokenValidatorTests.cs) and the
[defensive validation tests](../../tests/Doka.EntityFrameworkCore.MySql.Functional.Tests/Infrastructure/MySqlDefensiveValidationTests.cs)
run accepted and rejected tokens.

**Assumptions.** None beyond the supported engines.

### Database metadata does not become executable source

**Claim.** Hostile database metadata cannot become executable SQL or
generated source.

**Argument.** Reverse engineering keeps metadata as structured model data
until a naming or literal service of EF Core encodes it, and the output is a
build artifact that a developer reviews, not code the provider runs.
The design counters second-order injection, generated-code injection,
malformed identifier attacks, parser confusion and unsafe metadata logging.

**Evidence.** The
[database model factory tests](../../tests/Doka.EntityFrameworkCore.MySql.Tests/Scaffolding/MySqlDatabaseModelFactoryTests.cs),
the
[scaffolding scale tests](../../tests/Doka.EntityFrameworkCore.MySql.Integration.Tests/Scaffolding/MySqlScaffoldingScaleTests.cs)
and the
[round-trip tests](../../tests/Doka.EntityFrameworkCore.MySql.Integration.Tests/Scaffolding/MySqlScaffoldingRoundTripTests.cs)
cover bounded parsing, hostile metadata and the compilation of generated
contexts on every engine line.

**Assumptions.** A developer reviews generated code and migrations before
they run in production.

### Provider telemetry carries no sensitive payload

**Claim.** Provider telemetry excludes credentials, SQL, raw database and
object names, exception messages, stack traces and exception objects.

**Argument.** The provider emits stable identifiers and bounded
classification values instead of payloads, and detailed validation
information stays in the exception the application receives.
The design counters credential disclosure, customer-data leakage, log
injection, high-cardinality denial of service and secret-bearing exception
serialization.

**Evidence.** The
[diagnostics governance tests](../../tests/Doka.EntityFrameworkCore.MySql.Tests/Diagnostics/MySqlDiagnosticsGovernanceTests.cs),
the
[logger message tests](../../tests/Doka.EntityFrameworkCore.MySql.Tests/Diagnostics/MySqlLoggerMessagesTests.cs) and
the
[observability contract tests](../../tests/Doka.EntityFrameworkCore.MySql.Tests/Diagnostics/MySqlObservabilityContractTests.cs)
bind the implementation to
[`observability-contract.json`](../../tests/Doka.EntityFrameworkCore.MySql.Tests/Diagnostics/observability-contract.json).

**Assumptions.** The application leaves sensitive-data logging of EF Core
off where the exporters must not see values.

### Cache telemetry and boundaries hold

**Claim.** Cache telemetry excludes cache keys, values and connection
strings, and cache operations keep their expiration, cancellation and
buffer-ownership boundaries.

**Argument.** The cache logs one cleanup failure event without key, value or
connection string; expiration uses the UTC clock of the database; a canceled
operation does not discard completed work; a caller-owned buffer is only
written, never kept.

**Evidence.** The
[cleanup failure tests](../../tests/Doka.EntityFrameworkCore.MySql.Integration.Tests/Caching/MySqlDistributedCacheIntegrationTests.CleanupFailures.cs),
the
[cancellation tests](../../tests/Doka.EntityFrameworkCore.MySql.Integration.Tests/Caching/MySqlDistributedCacheIntegrationTests.Cancellation.cs)
and the [input tests](../../tests/Doka.EntityFrameworkCore.MySql.Tests/Caching/MySqlCacheInputTests.cs) run these
cases.

**Assumptions.** The cache table is used by this cache only.

### Failures do not repeat or leak work

**Claim.** Retry, cancellation, connection, transaction and migration-lock
behavior cannot silently duplicate unsafe operations or leak invalid state.

**Argument.** Only classified transient failures are retried, an unknown
commit outcome is terminal, and schema changes are serialized through a
dedicated lock connection whose lifecycle is independent of pooled commands.
The design counters duplicate writes, lost cancellation, leaked session
state, stale pooled connections, overlapping migrations and retained advisory
locks.

**Evidence.** The
[execution strategy tests](../../tests/Doka.EntityFrameworkCore.MySql.Tests/Resilience/MySqlExecutionStrategyTests.cs),
the
[scoped migration command tests](../../tests/Doka.EntityFrameworkCore.MySql.Tests/Migrations/MySqlScopedMigrationCommandTests.cs),
the
[advisory lock tests](../../tests/Doka.EntityFrameworkCore.MySql.Tests/Migrations/MySqlAdvisoryLockLifecycleStressTests.cs)
and the
[pool and failover tests](../../tests/Doka.EntityFrameworkCore.MySql.Integration.Tests/Infrastructure/MySqlPoolAndFailoverContractTests.cs)
cover the algorithms and the lifecycle that the database sees.

**Assumptions.** The application runs writes that must not repeat inside a
transaction or makes them idempotent.

### Release evidence belongs to the released bytes

**Claim.** CI and release evidence remains bound to the source revision it
represents.

**Argument.** Qualification happens before the irreversible publication and
attests the commit; the signed tag, the candidate manifest, the provenance
of every package, the release assets and the packages read back from
nuget.org must name the same commit and the same bytes.
The design counters artifact substitution, stale evidence reuse, tag
movement, workflow impersonation, partial publication ambiguity and mutable
release assets.

**Evidence.** The stages and attestations of the
[release process](../release-process.md), the workflow
[`release-candidate.yml`](../../.github/workflows/release-candidate.yml)
and the checks of [Verify a release](release-verification.md), which a user
can repeat for every release.

**Assumptions.** GitHub, nuget.org and the signing key of the maintainer are
not compromised.

## Secure deployment requirements

- Grant the database account of the application only the privileges it
  needs: the provider adds none and removes none.
- Select the transport security of the connection: the provider passes the
  TLS, authentication and certificate options of MySqlConnector through
  unchanged.
- Protect credentials, certificates, networks, database servers and
  telemetry backends: they are outside the library.
- Review reverse-engineered code and migrations before they run in
  production: the provider keeps them reviewable, it does not judge them.
- Keep raw SQL free of untrusted input: the provider does not check SQL that
  the application writes.
- Use the bundled Docker services for development only: they publish known
  test credentials on the IPv4 loopback address.

| Limit | Default | Recommended for untrusted input |
| --- | --- | --- |
| Structural parser frames of a spatial value | 256, fixed | the fixed value |
| Cached engine-version profiles | 128, fixed | the fixed value |
| Cache key length | 1,024 UTF-8 bytes, fixed | the fixed value |

## Review triggers

A control does not replace another: a valid checksum does not replace the
identity of the signer, and an attestation does not replace the package
signature or the behavior at run time. A review confirms that each claim
still matches `SECURITY.md`, follows every new trust boundary through its
argument, names the tests or checks behind every new control, records an
accepted residual risk in a decision record, and changes or removes a claim
whose evidence no longer exists. It is due on any of these events:

- A new major version of EF Core, MySqlConnector, a database engine family or
  the target framework.
- A change of SQL generation, raw SQL, migrations, scaffolding, code
  generation, retry, transactions, connections, authentication, TLS or
  telemetry.
- A change of publication, signing, attestation, workflow permissions or
  secret access.
- A change of the platform matrix or of the security policy.
- A confirmed vulnerability, a bypass, a privacy incident or an upstream
  advisory that affects a boundary above.
