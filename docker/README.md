# Database images

## Images

`compose.yml` pins every image by tag and by the digest of its
multi-platform index; no other file holds a pin.

| Service | Image | Used by |
| --- | --- | --- |
| `mysql84` | `mysql:8.4.13` | specification and integration tests, samples, engine contracts, benchmarks |
| `mysql97` | `mysql:9.7.4` | specification and integration tests, samples, benchmarks |
| `mariadb1011` | `mariadb:10.11.20` | the same |
| `mariadb114` | `mariadb:11.4.14` | the same |
| `mariadb118` | `mariadb:11.8.10` | specification and integration tests, samples, engine contracts, benchmarks |
| `mariadb123` | `mariadb:12.3.4` | specification and integration tests, samples, benchmarks |

## How tests use the images

The test utilities embed `compose.yml` as a resource and read the `image:`
line of a service, and the test scripts under `eng/testing/` start the
services of a run as their own Compose project on free loopback ports. Each
run removes its containers and volumes when it ends, so no server outlives a
run.

## Update an image

Change the tag and the digest of the service in the same commit as the test
changes the new version needs. The current index digest of a tag:

```sh
docker buildx imagetools inspect mariadb:12.3.4 --format '{{json .Manifest.Digest}}'
```

Expected: the digest of the multi-platform index in quotes, `"sha256:..."`;
without the quotes it is the value after `@` in the `image:` line.

## Run a database locally

Start a service and wait until it is healthy:

```sh
docker compose -f docker/compose.yml up -d --wait mysql84
```

Expected: `Container docker-mysql84-1 Healthy`. Run a sample against it:

```sh
dotnet run --project samples/GettingStarted/GettingStarted.csproj
```

The sample creates its own database on the server and removes it on exit;
the [samples](../samples/README.md) describe how to select another service.

## Connect from an IDE

| Service | Host and port | Database | User | Password |
| --- | --- | --- | --- | --- |
| `mariadb1011` | `127.0.0.1:33066` | `doka_provider` | `doka` | `doka_password` |
| `mariadb114` | `127.0.0.1:33067` | `doka_provider` | `doka` | `doka_password` |
| `mysql84` | `127.0.0.1:33068` | `doka_provider` | `doka` | `doka_password` |
| `mariadb118` | `127.0.0.1:33069` | `doka_provider` | `doka` | `doka_password` |
| `mysql97` | `127.0.0.1:33070` | `doka_provider` | `doka` | `doka_password` |
| `mariadb123` | `127.0.0.1:33071` | `doka_provider` | `doka` | `doka_password` |

Every server accepts the user `root` with the password `root_password`, which
the samples need to create their databases. These are local defaults for
development; one variable per service, for example `DOKA_MYSQL84_PORT`,
overrides its port.

## Stop and clean up

```sh
docker compose -f docker/compose.yml down
```

stops the servers and keeps their data. This command deletes the data as
well:

```sh
docker compose -f docker/compose.yml down --volumes
```
