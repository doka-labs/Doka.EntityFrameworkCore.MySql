# Roadmap

This roadmap describes intent, not a commitment. Items can change or be dropped; commitments are made only in [Support and qualification](docs/support-and-qualification.md).

Last reviewed on 2026-12-05. The direction and the non-goals cover at least the twelve months after that date.

## Direction

### Maintain both release lines

Fix defects of correctness, data integrity, security, migrations, query
semantics and type mapping on the 11.x and the 10.x line, and keep the public
API small: new surface is added only when a supported scenario cannot be
expressed safely through EF Core or an existing provider contract. Horizon:
every 11.x and 10.x version.

### Follow the supported dependencies and engines

Qualify new patches of EF Core 10, new versions of MySqlConnector 2.x and 3.x
and new patches of each MySQL and MariaDB LTS line before a range or an image
pin moves, and prefer updates that remove a vulnerability. A new engine LTS
line enters through a recorded decision with its capabilities and the full
test matrix. Horizon: every 10.x version.

### Move to the next platform major

Release the provider for .NET 12 and EF Core 12 as a new major version, with
its own validation of the EF Core services the provider replaces, of the
public API, of trimming and of the specification suites, while 11.x continues
as a maintenance line. Horizon: 12.0.

## Explicit non-goals

- Support for MySQL or MariaDB lines that have reached their end of life: the
  vendors no longer fix them, and the tests could not run against a patched
  server.
- A statement of compatibility with Azure Database for MySQL or Amazon Aurora
  MySQL: no test runs against a managed service.
- An ADO.NET driver other than MySqlConnector: the provider relies on its
  protocol, pooling and cancellation behavior.
- API or feature parity with another MySQL provider: the contract is EF Core
  and the supported engines, not another provider.
- Client evaluation that hides an unsupported query: it would return results
  at a cost the application cannot see.
- Authentication, authorization, tenant isolation, network policy or database
  privileges: they belong to the application and its operator.
- Benchmarks as a release gate: timing depends on the machine and would fail
  builds for reasons outside the code.

## Review triggers

- A new major version of .NET or EF Core, or a new MySQL or MariaDB LTS line.
- A vulnerability that requires a change of a dependency range or of the
  support policy.
- A confirmed requirement of an application that changes the priorities.
- A decision record that changes an item or a non-goal above.
