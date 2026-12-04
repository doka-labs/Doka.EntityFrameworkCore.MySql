using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Storage;

public sealed class DoubleTypeMySqlFixture : RelationalTypeFixtureBase<double>
{
    public override double Value { get; } = 30.5d;

    public override double OtherValue { get; } = 30d;

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
