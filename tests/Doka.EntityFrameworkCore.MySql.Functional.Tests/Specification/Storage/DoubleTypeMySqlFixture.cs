using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

public sealed class DoubleTypeMySqlFixture : RelationalTypeFixtureBase<double>
{
    public override double Value { get; } = 30.5d;

    public override double OtherValue { get; } = 30d;

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
