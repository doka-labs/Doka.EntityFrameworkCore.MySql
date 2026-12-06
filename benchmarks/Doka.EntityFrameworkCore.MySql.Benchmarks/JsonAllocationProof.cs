namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

/// <summary>The complete evidence emitted after the allocation window has closed.</summary>
/// <param name="SchemaVersion">The fixed proof format version.</param>
/// <param name="Scenario">The explicitly requested workload.</param>
/// <param name="Iterations">The number of comparer or empty-control calls in the retained window.</param>
/// <param name="ProcessId">The identity of the isolated measurement process.</param>
/// <param name="ManagedThreadId">The identity of the synchronously measured thread.</param>
/// <param name="Runtime">The actual runtime executing the workload.</param>
/// <param name="AllocatedBytes">The exact same-thread allocation delta.</param>
/// <param name="ResultMatches">Whether every invocation preserved the expected comparer result.</param>
/// <param name="Gen0Collections">Generation-zero collections overlapping the window.</param>
/// <param name="Gen1Collections">Generation-one collections overlapping the window.</param>
/// <param name="Gen2Collections">Generation-two collections overlapping the window.</param>
/// <param name="BackgroundGcBefore">The last background-GC index before sampling.</param>
/// <param name="BackgroundGcAfter">The last background-GC index after sampling.</param>

// WHY: The parent process reads these properties from serialized JSON, not direct CLR access.
// ReSharper disable NotAccessedPositionalProperty.Global
internal sealed record JsonAllocationProof(
    int SchemaVersion,
    string Scenario,
    int Iterations,
    int ProcessId,
    int ManagedThreadId,
    string Runtime,
    long AllocatedBytes,
    bool ResultMatches,
    int Gen0Collections,
    int Gen1Collections,
    int Gen2Collections,
    long BackgroundGcBefore,
    long BackgroundGcAfter
);
