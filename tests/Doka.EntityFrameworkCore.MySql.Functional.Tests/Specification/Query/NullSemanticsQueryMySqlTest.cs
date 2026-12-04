using Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Fixtures;
using Microsoft.EntityFrameworkCore.TestModels.NullSemanticsModel;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class NullSemanticsQueryMySqlTest : NullSemanticsQueryTestBase<NullSemanticsQueryMySqlFixture>
{
    public NullSemanticsQueryMySqlTest(
        NullSemanticsQueryMySqlFixture fixture
    ) : base(fixture) { }

    protected override NullSemanticsContext CreateContext(
        bool useRelationalNulls = false
    )
    {
        var optionsBuilder = new DbContextOptionsBuilder(Fixture.CreateOptions());

        if (useRelationalNulls)
        {
            new MySqlDbContextOptionsBuilder(optionsBuilder).UseRelationalNulls();
        }

        var context = new NullSemanticsContext(optionsBuilder.Options);
        context.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;

        return context;
    }
}
