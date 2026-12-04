namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Applications;

/// <summary>
/// Verifies relationship fixup for notification entities.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class
    NotificationEntitiesMySqlTest : NotificationEntitiesTestBase<NotificationEntitiesMySqlTest.MySqlFixture>
{
    public NotificationEntitiesMySqlTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    public sealed class MySqlFixture : NotificationEntitiesFixtureBase
    {
        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
    }
}
