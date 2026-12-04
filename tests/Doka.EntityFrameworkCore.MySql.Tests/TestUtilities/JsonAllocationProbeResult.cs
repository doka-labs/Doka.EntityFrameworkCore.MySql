namespace Doka.EntityFrameworkCore.MySql.Tests;

/// <summary>The unchanged measured result after independent process and GC-window validation.</summary>
/// <param name="AllocatedBytes">The exact same-thread allocation delta, without a noise allowance.</param>
/// <param name="ResultMatches">Whether the actual comparer preserved its expected result.</param>
internal readonly record struct JsonAllocationProbeResult(
    long AllocatedBytes,
    bool ResultMatches
);
