using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

public sealed class StringTypeMySqlFixture : RelationalTypeFixtureBase<string>
{
    public override string Value { get; } = "foo";

    public override string OtherValue { get; } = "bar";

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
