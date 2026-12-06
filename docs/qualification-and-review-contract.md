# Qualification and review contract

This document holds the provider contracts that qualification and review
enforce beyond the release procedure: the configuration and failure modes
that the integration tests must cover, the stable diagnostics taxonomy, the
review obligations of a pull request, and the cadence in which upstream
changes are reviewed. [Release governance](release-governance.md) holds the
rules of a release itself.

## Integration configuration and failure contract

The integration job of every pull request and release candidate, the weekly
maintenance run and the explicit local full-matrix command cover configuration
and failure modes that unit tests or a healthy default connection cannot
prove:

- provider-generated text literals are executed with the default SQL mode,
  `NO_BACKSLASH_ESCAPES`, `ANSI_QUOTES`, and their strict combined form
- static and dynamically indexed JSON paths apply JSON-path escaping first and
  then use the same mode-independent SQL literal generator as other text
- the reusable driver, lifecycle, network-fault, operability, transaction, and
  cross-layer observability contracts run on all six active LTS targets
- test-owned certificate authorities and server/client certificates prove
  verified TLS, rejected plaintext, rejected untrusted and name-mismatched
  certificates, password success/failure, engine-default authentication
  plugins, and `REQUIRE X509` client authentication
- bounded pools prove saturation timeout, cancellation, recovery, physical
  connection reuse, session reset, and broken-connection eviction
- a deliberately unreachable first address followed by the live test proxy
  proves ordered multi-host failover through an actual provider query

`.github/workflows/tests-integration.yml` selects every active MySQL and
MariaDB LTS target and runs without a filter; the CI, the release candidate
and the weekly `.github/workflows/maintenance.yml` call it. The runner
persists its selected targets, filter, exit code and full-matrix marker so the
result remains auditable.

MySQL-family DDL accepts only its quoted comment-literal grammar, so the
provider cannot use the general `_utf8mb4 X'...'` expression form directly
after `COMMENT`. For comment statements containing a backslash, generated SQL
uses a server-executable comment to save the session mode, adds
`NO_BACKSLASH_ESCAPES` without removing existing modes, emits the quoted DDL,
and appends restoration of the exact previous mode. MySqlConnector treats the
script wrapper as a comment while MySQL and MariaDB execute its contents, so
generated scripts do not require `Allow User Variables=true`.

Runtime migrations do not rely on sequential server statements for recovery.
The provider keeps one physical connection open, captures `sql_mode`
client-side, executes the DDL, and restores the captured value after success,
failure, or cancellation. The runtime path neither overwrites nor consumes a
caller-owned user variable. A failed restore forcibly closes the physical
connection and clears the pool. Live readback verifies comment bytes, exact
mode restoration, cancellation recovery, same-session reuse, forced eviction,
and pool behavior. Cleanup failure is terminal for the provider execution
strategy because DDL may already be committed and cannot be safely replayed.
Generated scripts have no portable failure-finally mechanism; the repository
gate executes them in a process-owned client and discards that session on any
failure.

JSON member names that are not identifiers are quoted and escaped at the JSON
path layer. The complete static path, or each literal chunk of a dynamic path,
then flows through the central SQL literal generator. Backslashes used by JSON
path syntax therefore reach the JSON parser as UTF-8 hexadecimal text instead
of being reinterpreted by the SQL parser. The live matrix covers quote,
backslash, and apostrophe member names under every supported SQL mode.

MariaDB certificate-negative tests use a test-owned account with an empty
password. MySqlConnector 2.6.1 contains a narrowly scoped MariaDB compatibility
path that can accept an otherwise invalid server certificate when no TLS
verification option is configured and the certificate fingerprint proves the
password exchange. Removing the password from this isolated negative-test
identity prevents that separate compatibility path from masking certificate
validation. Normal password and mutual-TLS identities are exercised
independently.

## Diagnostics categories

The stable provider logging taxonomy is:

- `Doka.EntityFrameworkCore.MySql.Configuration`
- `Doka.EntityFrameworkCore.MySql.Query`
- `Doka.EntityFrameworkCore.MySql.Update`
- `Doka.EntityFrameworkCore.MySql.Migrations`
- `Doka.EntityFrameworkCore.MySql.Scaffolding`
- `Doka.EntityFrameworkCore.MySql.Resilience`
- `Doka.EntityFrameworkCore.MySql.Spatial`

Provider events emitted from EF Core model validation use
`Microsoft.EntityFrameworkCore.Model.Validation` instead of retaining a
context-specific logger inside the singleton model validator.

These category names are documentation-safe and test-backed. Renaming or repurposing them requires:

1. a deliberate planning update
2. matching test updates
3. an explicit PR justification

## Stable `MySqlEventId` ranges

`MySqlEventId` values remain allocated by subsystem:

- `1000-1099`: configuration
- `1100-1199`: migrations and advisory locks
- `1400-1499`: scaffolding
- `1500-1599`: resilience
- `1600-1699`: spatial
- `1700-1799`: update and batch sizing

The current baseline uses these exact IDs:

- Configuration:
  - `1000` `ServerVersionResolved`
  - `1001` `InvalidConfiguration`
  - `1002` `SchemaUnsupported`
  - `1003` `KeyOrIndexMaxLengthRequired`
  - `1004` `ImplicitDecimalPrecisionDefaulted`
  - `1005` `UnsupportedServerVersion`
- Migrations:
  - `1100` `MigrationLockAcquired`
  - `1101` `MigrationLockTimeout`
  - `1102` `LockReleaseFailed`
  - `1103` `MigrationLockAcquireFailed`
  - `1110` `MigrationOperationHandlerSelected`
  - `1111` `InvalidMigrationOperationHandlerRegistration`
  - `1112` `MigrationOperationHandlerFailed`
  - `1113` `MigrationOperationHandlerContractViolation`
  - `1114` `UnknownMigrationOperation`
- Resilience:
  - `1500` `RetryAttempt`
  - `1501` `RetryLimitExceeded`
  - `1502` `SoftCancellation`
  - `1503` `HardCancellation`
  - `1504` `CommandTimeoutExhausted`
  - `1505` `CommitUnknown`
- Scaffolding:
  - `1403` `ForeignKeyPrincipalTableNotScaffolded`
- Spatial:
  - `1600` `MissingSpatialPackageDuringScaffolding`
  - `1601` `InvalidSpatialIndexConfiguration`
  - `1602` `MissingSpatialTranslation`
  - `1603` `SpatialSridMismatchDetected`
- Update:
  - `1700` `BulkInsertParameterCountCapped`
  - `1701` `BulkInsertPacketSizeCapped`

New provider events must stay inside an approved subsystem range, update this document, and add or adjust coverage in the diagnostics-governance tests in the same change.

## Review expectations

Release hardening keeps review obligations explicit:

- every PR that changes provider options, public API shape, engine-difference handling, or supported-engine policy must describe the contract impact in the PR summary
- diagnostics changes must call out:
  - affected categories
  - affected `MySqlEventId` values or ranges
  - affected benchmark, compatibility, or release-candidate evidence paths when applicable
- benchmark-impacting or compatibility-impacting changes must point to the relevant evidence workflow or explain why no evidence path changed
- migration-operation handler SPI changes must reconcile the exact-type
  registry, public API, feature projection, package boundary, diagnostics,
  observability contract, and dispatch benchmark in the same PR
- a handler package must prove its options-extension registration, generated
  SQL, engine matrix, recovery behavior, and packed-consumer boundary in its
  own independently authoritative release gate; the provider does not depend
  on or trigger that package's workflow

The repository PR template is the review seam for these obligations. Every
governance and evidence row must declare whether its contract is `unchanged`
or `changed`; leaving the unaffected alternative unchecked is not evidence.
Validation rows use `passed`, `not applicable`, or `pending`. A passed row must
identify its execution evidence, a not-applicable row must explain why the
change cannot exercise that path, and no pending row may remain when the PR is
marked ready for review.

## Upstream cadence and servicing SLA

The repo-local servicing model is operational rather than informal:

- weekly upstream triage
- monthly compatibility review
- supported-engine lifecycle review whenever an upstream engine enters or leaves vendor-supported maintenance

The project-level servicing SLA stays binding:

- preview or RC analysis plus an adaptation plan within 7 calendar days of the upstream drop
- GA-compatible package or clearly labeled RC package within 14 calendar days of EF/.NET GA
- critical servicing fixes within 7 calendar days after a confirmed regression bug

These targets are release-governance gates, not marketing copy.

## Expected repo-reviewable outputs

The cadence above is considered operational only when the repository captures explicit review outputs:

- Weekly upstream triage issue:
  - source link or release reference
  - reviewed date
  - owner
  - exactly one impact disposition:
    - code change required
    - reviewed no-op
    - backlog follow-up required
  - explicit `unchanged` or `changed` dispositions for public API, engine
    differences, diagnostics or governance, and supported-engine policy
  - evidence for a reviewed no-op or a target release and issue link for work
- Monthly compatibility review issue:
  - review month
  - reviewed date
  - owner
  - required `qualified`, `follow-up required`, or `not qualified` status for
    MySQL `8.4` and `9.7` plus MariaDB `10.11`, `11.4`, `11.8`, and `12.3`
  - lifecycle change notes for supported engines
  - SLA risk notes
  - resulting actions or explicit no-op

The repository issue forms are the review seam for these outputs. Required
dropdowns make each disposition singular and complete before submission, while
required evidence fields prevent an empty no-op from becoming a review record.
The forms intentionally stay repo-local and do not rely on GitHub organization
labels, automations, or protected metadata outside the repository itself.

## Scope boundaries

This governance baseline:

- it supports repo-local hardening, immutable evidence inventory, and hosted
  artifact provenance
- GitHub artifact attestation is not NuGet repository signing and does not
  publish a package
- Azure Database for MySQL live validation remains an external canary when
  credentials become available; the provider contract does not depend on that
  account existing
- NuGet publication and post-publication install/readback are explicit,
  manually authorized release operations; Aurora MySQL is outside the
  advertised matrix

## Primary sources

- MySQL, [Hexadecimal Literals][mysql-hex-literals], retrieved 2026-07-31.
- MariaDB, [Hexadecimal Literals][mariadb-hex-literals], retrieved 2026-07-31.
- MySQL, [Comments][mysql-comments], retrieved 2026-07-31.
- MariaDB, [Comment Syntax][mariadb-comments], retrieved 2026-07-31.
- MySQL, [Functions That Search JSON Values][mysql-json-search], retrieved
  2026-07-31.
- MariaDB, [JSONPath Expressions][mariadb-json-path], retrieved 2026-07-31.
- MySQL, [Using Encrypted Connections][mysql-encrypted-connections], retrieved
  2026-07-31.
- MariaDB, [Securing Connections for Client and Server][mariadb-tls], retrieved
  2026-07-31.
- MySqlConnector, [Connection Options][mysqlconnector-options], retrieved
  2026-07-31.
- MySqlConnector 2.6.1, [`ServerSession` certificate validation source][mysqlconnector-server-session],
  retrieved 2026-07-31.

[mysql-hex-literals]: https://dev.mysql.com/doc/refman/8.4/en/hexadecimal-literals.html
[mariadb-hex-literals]: https://mariadb.com/docs/server/reference/sql-structure/sql-language-structure/hexadecimal-literals
[mysql-comments]: https://dev.mysql.com/doc/refman/8.4/en/comments.html
[mariadb-comments]: https://mariadb.com/docs/server/reference/sql-statements/comment-syntax
[mysql-json-search]: https://dev.mysql.com/doc/refman/8.4/en/json-search-functions.html
[mariadb-json-path]: https://mariadb.com/docs/server/reference/sql-functions/special-functions/json-functions/jsonpath-expressions
[mysql-encrypted-connections]: https://dev.mysql.com/doc/refman/8.4/en/using-encrypted-connections.html
[mariadb-tls]: https://mariadb.com/docs/server/security/securing-mariadb/securing-mariadb-encryption/encryption-data-in-transit
[mysqlconnector-options]: https://mysqlconnector.net/connection-options/
[mysqlconnector-server-session]: https://github.com/mysql-net/MySqlConnector/blob/2.6.1/src/MySqlConnector/Core/ServerSession.cs
