namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query.Fixtures;

/// <summary>
/// Centralizes provider wiring for the official query-model fixtures. Each fixture keeps
/// its upstream model and seed data intact and changes only the relational test-store factory.
/// </summary>
public sealed class ComplexNavigationsMySqlFixture : ComplexNavigationsQueryRelationalFixtureBase
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
