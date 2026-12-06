namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>Starts the shared database servers before the first test class and removes them after the last.</summary>
internal sealed class IntegrationTestAssemblyRunner : XunitTestAssemblyRunner
{
    private readonly bool _requiresDatabase;
    private IntegrationDatabaseFixture? _databaseFixture;

    public IntegrationTestAssemblyRunner(
        ITestAssembly testAssembly,
        IReadOnlyCollection<IXunitTestCase> testCases,
        IMessageSink diagnosticMessageSink,
        IMessageSink executionMessageSink,
        ITestFrameworkExecutionOptions executionOptions
    ) : base(testAssembly, testCases, diagnosticMessageSink, executionMessageSink, executionOptions)
    {
        var attributeName = typeof(IntegrationDatabaseTestAttribute).AssemblyQualifiedName!;
        _requiresDatabase = testCases.Any(testCase => testCase
            .TestMethod
            .TestClass
            .Class
            .GetCustomAttributes(attributeName)
            .Any());
    }

    protected override async Task AfterTestAssemblyStartingAsync()
    {
        await base
            .AfterTestAssemblyStartingAsync()
            .ConfigureAwait(false);

        if (!_requiresDatabase)
        {
            return;
        }

        // WHY: An assembly-owned session can outlive concurrently running class
        // collections; a collection fixture would serialize all of those classes.
        var fixture = new IntegrationDatabaseFixture();
        await fixture
            .InitializeAsync()
            .ConfigureAwait(false);

        _databaseFixture = fixture;
    }

    protected override async Task BeforeTestAssemblyFinishedAsync()
    {
        try
        {
            if (_databaseFixture is not null)
            {
                await _databaseFixture
                    .DisposeAsync()
                    .ConfigureAwait(false);

                _databaseFixture = null;
            }
        }
        finally
        {
            await base
                .BeforeTestAssemblyFinishedAsync()
                .ConfigureAwait(false);
        }
    }
}
