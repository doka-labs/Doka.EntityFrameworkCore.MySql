namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

/// <summary>Retains accepted evaluation identities for the common allocation/resource policy.</summary>
internal enum PerformanceEvaluationMode
{
    /// <summary>Retains the legacy policy identity without enabling host-sensitive rejection.</summary>
    Full,

    /// <summary>Enforces allocations and resource correctness while retaining host-sensitive diagnostics.</summary>
    AllocationsOnly,
}
