# Deployment and recovery

## Before deployment

- The server version is in the
  [platform matrix](../support-and-qualification.md#platform-matrix).
- The migration of the release was generated as a script or a bundle and
  reviewed; [Migrations](../guides/migrations.md) describes the deployment
  modes.
- Only one migrator runs per database; a second one waits for the migration
  lock.
- The dashboards and alerts use the signals of
  [Diagnostics and observability](../guides/diagnostics-and-observability.md).
- Writes that must not repeat run in a transaction with a verification of
  their outcome, as
  [Resilience and topology](../guides/resilience-and-topology.md) describes.

## Incident evidence

Before any intervention, keep:

- the time, the affected database and the version of the packages;
- the provider events with their event identifiers and the traces of the
  affected operations;
- the output of `SHOW PROCESSLIST` and, for a lock, of
  `SELECT IS_USED_LOCK('__ef_migrations_lock:<database>')`;
- the migration artifact that was running and the content of
  `__EFMigrationsHistory`.

## Routing table

| Symptom | Case |
| --- | --- |
| A migration fails to start with a `TimeoutException` about the advisory lock | [Migration lock is held](#migration-lock-is-held) |
| A migration fails in a custom operation handler | [Migration-operation handler failed](#migration-operation-handler-failed) |
| A commit throws and the event `CommitUnknown` is logged | [Commit outcome is unknown](#commit-outcome-is-unknown) |
| `doka_mysql_retry_exhausted_total` increases | [Retry budget is exhausted](#retry-budget-is-exhausted) |
| `doka_mysql_cancellation_total{path=hard}` stays above its baseline | [Hard cancellations accumulate](#hard-cancellations-accumulate) |
| `doka_mysql_command_timeout_total` increases | [Commands time out](#commands-time-out) |

<a id="mysql-migration-lock-failure"></a>

## Migration lock is held

**Detect.** A migrator ends with a `TimeoutException` that names an advisory
lock scope, after waiting 60 seconds.

**Collect evidence.** The owner of the lock and its session:

```sql
SELECT IS_USED_LOCK('__ef_migrations_lock:<database>') AS owner_connection_id;
```

**Act.**

1. If another migrator is running, wait for it and start the migration again.
2. If the owner is a session of a migrator that ended, follow
   [the lock procedure](../guides/migrations.md#mysql-migration-lock-failure)
   to end that session.

**Verify.** `IS_USED_LOCK` returns `NULL`, and the migration starts.

<a id="mysql-migration-operation-handler-failure"></a>

## Migration-operation handler failed

**Detect.** `doka_mysql_migration_operation_handler_failures_total` or
`doka_mysql_migration_operation_handler_contract_violations_total` increases,
and the migration ends with an exception of the handler pipeline.

**Collect evidence.** The migration artifact, the registered handler packages
and their versions.

**Act.**

1. Do not run the same artifact again: the generation fails in the same way.
2. Follow
   [the handler failure procedure](../guides/migrations.md#custom-migration-operation-handler-failure).

**Verify.** A newly generated artifact applies without a handler event.

<a id="mysql-commit-unknown"></a>

## Commit outcome is unknown

**Detect.** A commit throws, and the provider logs `CommitUnknown` (event
identifier 1505).

**Collect evidence.** The identifier of the business operation and the rows
it should have written.

**Act.**

1. Check with the verification query of the operation whether the commit was
   applied.
2. Repeat the operation only when it was not applied;
   [Resilience and topology](../guides/resilience-and-topology.md#mysql-commit-unknown)
   shows the pattern that does both automatically.

**Verify.** The rows of the operation exist exactly once.

<a id="mysql-retry-exhausted"></a>

## Retry budget is exhausted

**Detect.** `doka_mysql_retry_exhausted_total` increases within five minutes.

**Collect evidence.** The `db.retry.exhausted` span with its preceding
`db.retry.attempt` spans and the command span of the driver.

**Act.**

1. Stop automatic retries of the affected operation while the error persists.
2. Check the health of the database, the saturation of the pool and the
   network path, as
   [Diagnostics and observability](../guides/diagnostics-and-observability.md#mysql-retry-exhausted)
   describes.

**Verify.** The counter stops increasing after the cause is removed.

<a id="mysql-hard-cancellation"></a>

## Hard cancellations accumulate

**Detect.** `doka_mysql_cancellation_total{path=hard}` stays above the
baseline of the service for fifteen minutes.

**Collect evidence.** The long-running statements of `SHOW PROCESSLIST`, the
load of the server and the network latency.

**Act.**

1. Find the statements that do not end on a cooperative cancellation.
2. Follow
   [Diagnostics and observability](../guides/diagnostics-and-observability.md#mysql-hard-cancellation).

**Verify.** The pool has replaced the closed connections, and the rate is
back at its baseline.

<a id="mysql-command-timeout"></a>

## Commands time out

**Detect.** `doka_mysql_command_timeout_total` increases beyond the timeout
budget of the service.

**Collect evidence.** The `db.operation.timeout` span, the command span of
MySqlConnector and the command event of EF Core.

**Act.**

1. Determine whether a changed query plan, blocking, capacity or transport
   latency causes the timeouts; do not raise the timeout first.
2. Follow
   [Diagnostics and observability](../guides/diagnostics-and-observability.md#mysql-command-timeout).

**Verify.** The counter stops increasing with the original timeout.

## Resume criteria

Normal operation is reached when no migration lock is held, the migration
history matches the deployed version, the counters of the routing table have
stopped increasing, and the pool serves commands without hard cancellations.
