namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Starts the shared database servers once per selected test run while leaving
/// independent test classes in separate xUnit collections.
/// </summary>
public sealed class IntegrationTestFramework : XunitTestFramework
{
    /// <summary>Initializes the integration test framework.</summary>
    /// <param name="messageSink">The runner diagnostic sink.</param>
    public IntegrationTestFramework(
        IMessageSink messageSink
    ) : base(messageSink) { }

    /// <inheritdoc />
    protected override ITestFrameworkExecutor CreateExecutor(
        AssemblyName assemblyName
    ) => new IntegrationTestFrameworkExecutor(
        assemblyName,
        SourceInformationProvider,
        DiagnosticMessageSink);
}
