# Performance baseline operations

Status: the benchmark gate, its checked-in budgets and the baseline automation
are retired. The filename remains stable for published links. Benchmarks are
started explicitly as described in [Benchmarks](../../benchmarks/README.md),
and no measured value is a threshold.

## Accept an engine image update

`docker/compose.yml` is the one place that pins the server images. Tests and
benchmarks read the pins from it. After an image update, run:

```bash
./eng/quality-gates.sh
```

The compiled repository contract rejects a pin without a digest, a pin outside
the supported engine line and any copy of a pin outside the Compose file.

## .NET 11 benchmark tooling

The .NET 11 development line pins the official BenchmarkDotNet
`0.16.0-preview.2` because the latest stable `0.15.8` cannot validate the .NET 11
runtime. This is a benchmark/test dependency, not a dependency of any shipping
Doka package. Normal out-of-process execution, runtime identity and validators
remain in force. Replace the preview when an official stable release supports
.NET 11.

## Large cache write allocation samples

The single- and multi-segment large-write benchmarks measure a warm average
over 128 awaited writes per measurement window. The fixed invocation count
prevents CPU/time calibration from changing the denominator of the allocation
measurement. Their production methods, TLS, shared pools and GC sequence remain
unchanged.

This is not a per-request maximum or a cold-start guarantee. Shared pool
capacity can grow when async continuations return buffers on different threads;
those are real allocations and remain included in the raw measurement. Retain
cold-capacity diagnostics separately rather than describing their cost as fixed
or free.

A copy allocated on every write grows with the operation count and cannot be
amortized away by the fixed batch. One extra 1 MiB copy per write shows as about
1 MiB more per operation on every transport.

## Primary sources

- [BenchmarkDotNet documentation](https://benchmarkdotnet.org/articles/overview.html)
