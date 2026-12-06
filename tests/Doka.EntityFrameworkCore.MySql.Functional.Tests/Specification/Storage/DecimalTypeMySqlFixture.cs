using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

public sealed class DecimalTypeMySqlFixture : RelationalTypeFixtureBase<decimal>
{
    public override decimal Value { get; } = 30.5m;

    public override decimal OtherValue { get; } = 30m;

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
