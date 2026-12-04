namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

/// <summary>Keeps evidence failures and enforced regressions distinct from diagnostic observations.</summary>
/// <param name="WorkloadCount">The number of validated workload observations.</param>
/// <param name="ControlCount">The number of validated control observations.</param>
/// <param name="InvalidEvidence">Missing, inconsistent or unusable measurement evidence.</param>
/// <param name="Regressions">Valid measurements that violate an enforced budget.</param>
/// <param name="Diagnostics">Valid host-sensitive measurements retained without rejecting the run.</param>
internal sealed record PerformanceGateResult(
    int WorkloadCount,
    int ControlCount,
    IReadOnlyList<string> InvalidEvidence,
    IReadOnlyList<string> Regressions,
    IReadOnlyList<string> Diagnostics
);
