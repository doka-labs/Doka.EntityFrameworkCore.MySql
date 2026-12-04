using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Storage;

public sealed class StringTypeMySqlFixture : RelationalTypeFixtureBase<string>
{
    public override string Value { get; } = "foo";

    public override string OtherValue { get; } = "bar";

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
