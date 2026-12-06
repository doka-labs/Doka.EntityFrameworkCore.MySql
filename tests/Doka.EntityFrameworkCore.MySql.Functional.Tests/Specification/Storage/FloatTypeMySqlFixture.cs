using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

public sealed class FloatTypeMySqlFixture : RelationalTypeFixtureBase<float>
{
    public override float Value { get; } = 30.5f;

    public override float OtherValue { get; } = 30f;

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
