# Documentation

Doka.EntityFrameworkCore.MySql is an Entity Framework Core provider for MySQL
and MariaDB with a spatial extension and a distributed cache. These documents
explain how to configure and operate the packages, what they support, how
they are released and secured, and why they are built the way they are; the
[API reference](https://doka-labs.github.io/Doka.EntityFrameworkCore.MySql/)
describes every public type and member.

## How-to guides

| Document | Purpose |
| --- | --- |
| [Provider configuration](guides/provider-configuration.md) | Configure connections, server versions, context options and the model. |
| [Migration operations](guides/migrations.md) | Generate, deploy and recover migrations and their lock. |
| [Migration operation handlers](guides/migration-operation-handlers.md) | Add custom migration operations from a package. |
| [Query functions](guides/query-functions.md) | Use the translated string, date, JSON and spatial functions. |
| [Common table expressions](guides/ctes.md) | Compose ordinary and recursive common table expressions. |
| [Typed window functions](guides/window-functions.md) | Calculate over partitions, orderings and frames. |
| [Typed INSERT SELECT](guides/insert-select.md) | Insert the rows of a query on the server. |
| [Native UPSERT](guides/upsert.md) | Insert or update rows in one statement. |
| [Explicit locking reads](guides/locking-reads.md) | Read rows with `FOR UPDATE` and `FOR SHARE`. |
| [Temporal tables](guides/temporal-tables.md) | Keep and query the history of rows. |
| [Complex types](guides/complex-types.md) | Map complex types and their collections. |
| [Application character-set and collation defaults](guides/default-text-options.md) | Set character set and collation for a whole model. |
| [Distributed cache](guides/distributed-cache.md) | Deploy and use the cache of `Doka.Caching.MySql`. |
| [Diagnostics and observability](guides/diagnostics-and-observability.md) | Collect the events, traces and metrics of the provider. |
| [Resilience and topology operations](guides/resilience-and-topology.md) | Configure retries and run behind poolers, proxies and failover. |
| [Host integration examples](guides/host-integration-examples.md) | Run the provider in a Generic Host with OpenTelemetry and Serilog. |
| [IDE integration](guides/ide-integration.md) | Use the design-time services from an IDE. |
| [Migrating from Pomelo](guides/migrating-from-pomelo.md) | Move an application from the Pomelo provider. |
| [Troubleshooting](troubleshooting.md) | Find the cause and remedy of a symptom. |
| [Deployment and recovery](runbooks/deployment-and-recovery.md) | Prepare a deployment and recover from failures during operation. |
| [Release lines](operations/release-lines.md) | Prepare, activate and service a release line. |
| [Release publication](operations/release-publication.md) | Publish a version and recover from a failed publication. |
| [Verify a release](security/release-verification.md) | Check the signature, provenance and packages of a published release. |

## Reference

| Document | Purpose |
| --- | --- |
| [Support and qualification](support-and-qualification.md) | Supported frameworks, engines and dependencies, the tests behind them and their limits. |
| [Limitations](limitations.md) | Unsupported functions and known boundaries, by responsibility. |
| [Database engine limitations](limitations/database-engines.md) | The exact boundaries that MySQL and MariaDB impose, with their sources. |
| [EF Core limitations](limitations/ef-core.md) | The exact boundaries that EF Core imposes, with their sources. |
| [Qualification and review contract](qualification-and-review-contract.md) | The integration and failure contract, the diagnostics taxonomy and event ranges, review expectations and the servicing cadence. |
| [Repository settings](operations/repository-settings.md) | The settings of the repository, the environment, Pages and nuget.org. |
| [OpenSSF Best Practices evidence](openssf-best-practices.md) | The repository evidence for the OpenSSF Best Practices criteria and their current state. |

## Explanation

| Document | Purpose |
| --- | --- |
| [Architecture](architecture.md) | How responsibilities are divided between the packages and their areas. |
| [Release governance](release-governance.md) | The rules that every release follows. |
| [Release process](release-process.md) | The stages, attestations and guarantees of a release. |
| [Security design](security/security-design.md) | Trust boundaries, threats, controls and assurance cases. |
| [Secure development](security/secure-development.md) | The security checks of development and review. |
| [Engineering standards](engineering-standards.md) | The engineering rules this repository applies and its deliberate exceptions. |
| [Performance and memory evidence](performance/performance-evidence.md) | How benchmarks are run and read. |
| [Performance evidence reference](performance/performance-evidence-reference.md) | Earlier measurements with their hosts, versions and methods. |
| [Performance baseline operations](performance/performance-baseline-operations.md) | Notes on benchmark tooling and on accepting an engine image. |
| [Paired performance methodology](performance/paired-performance-methodology.md) | The retired paired measurement design and its findings. |
| [Enumeration performance measurements](performance/enumeration-performance.md) | Measurements of result enumeration. |
| [Decisions](decisions/README.md) | The architecture decision records. |
