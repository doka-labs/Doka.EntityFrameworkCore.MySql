namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Update;

/// <summary>
/// Executes the official complex-collection JSON update contract.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class ComplexCollectionJsonUpdateMySqlTest
    : ComplexCollectionJsonUpdateTestBase<
        ComplexCollectionJsonUpdateMySqlTest.ComplexCollectionJsonUpdateMySqlFixture>
{
    public ComplexCollectionJsonUpdateMySqlTest(
        ComplexCollectionJsonUpdateMySqlFixture fixture
    ) : base(fixture) { }

    protected override void ClearLog() => Fixture.TestSqlLoggerFactory.Clear();

    /// <summary>
    /// MySQL fixture for complex collections stored as JSON.
    /// </summary>
    public sealed class ComplexCollectionJsonUpdateMySqlFixture
        : ComplexCollectionJsonUpdateFixtureBase
    {
        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

        protected override bool RecreateStore => true;
    }
}
