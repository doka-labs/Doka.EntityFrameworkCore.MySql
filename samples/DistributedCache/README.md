# Distributed cache

Deploys the cache table with the script of `MySqlCacheSchema` and stores, reads
and removes an entry through `IDistributedCache` of `Doka.Caching.MySql`.

## Prerequisites

- .NET 11 SDK
- MySQL 8.4 (use `docker compose -f ../../docker/compose.yml up -d mysql84`)

## Run

```bash
dotnet run --project samples/DistributedCache/DistributedCache.csproj
```

## What it demonstrates

1. `MySqlCacheSchema.GetCreateScript()` run as the deployment step
2. `AddDistributedMySqlCache()` with connection string, schema and table
3. `SetAsync()`, `GetAsync()` and `RemoveAsync()` of the standard contract
