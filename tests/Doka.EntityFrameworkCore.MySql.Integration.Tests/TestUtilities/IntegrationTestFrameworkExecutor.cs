namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>Runs the selected test cases through the assembly runner that owns the database servers.</summary>
internal sealed class IntegrationTestFrameworkExecutor : XunitTestFrameworkExecutor
{
    public IntegrationTestFrameworkExecutor(
        AssemblyName assemblyName,
        ISourceInformationProvider sourceInformationProvider,
        IMessageSink diagnosticMessageSink
    ) : base(assemblyName, sourceInformationProvider, diagnosticMessageSink) { }

    protected override void RunTestCases(
        IEnumerable<IXunitTestCase> testCases,
        IMessageSink executionMessageSink,
        ITestFrameworkExecutionOptions executionOptions
    )
    {
        var selectedCases = testCases.ToArray();
        using var runner = new IntegrationTestAssemblyRunner(
            TestAssembly,
            selectedCases,
            DiagnosticMessageSink,
            executionMessageSink,
            executionOptions);

        // WHY: xUnit v2 exposes a synchronous executor hook, but the assembly
        // runner must await server startup and cleanup around parallel classes.
        runner
            .RunAsync()
            .GetAwaiter()
            .GetResult();
    }
}
