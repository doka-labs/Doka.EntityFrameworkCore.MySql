namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

/// <summary>Runs benchmark measurements and the isolated allocation probes.</summary>
public static class Program
{
    private const int FailedRunExitCode = 78;

    /// <summary>Executes benchmarks or one isolated allocation probe.</summary>
    /// <param name="args">BenchmarkDotNet arguments or an explicit allocation probe command.</param>
    /// <returns>Zero on success, or 78 when no benchmark ran or a benchmark failed.</returns>
    public static async Task<int> Main(
        string[] args
    )
    {
        try
        {
            if (args.Length > 0
                && string.Equals(args[0], "--allocation-probe", StringComparison.Ordinal))
            {
                if (args.Length != 2)
                {
                    throw new ArgumentException("--allocation-probe requires exactly one scenario.");
                }

                Console.WriteLine(JsonSerializer.Serialize(JsonAllocationProbe.Run(args[1])));

                return 0;
            }

            // WHY: The standalone command-line entry point has no caller cancellation token.
            var summaries = (await BenchmarkSwitcher
                    .FromAssembly(typeof(Program).Assembly)
                    .RunAsync(args, BenchmarkConfiguration.Create(), CancellationToken.None)
                    .ConfigureAwait(false))
                .ToArray();

            if (summaries.Length == 0)
            {
                await Console.Error.WriteLineAsync("BenchmarkDotNet did not execute any benchmark.");
                return FailedRunExitCode;
            }

            var failed = summaries.Any(summary =>
                summary.HasCriticalValidationErrors
                || HasFailedBenchmarkReports(summary.Reports));

            return failed
                ? FailedRunExitCode
                : 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return FailedRunExitCode;
        }
    }

    internal static bool HasFailedBenchmarkReports(
        IEnumerable<BenchmarkReport> reports
    ) => reports.Any(static report => !report.Success);
}
