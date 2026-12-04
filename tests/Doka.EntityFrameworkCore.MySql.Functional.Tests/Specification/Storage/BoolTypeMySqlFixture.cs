using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

public sealed class BoolTypeMySqlFixture : RelationalTypeFixtureBase<bool>
{
    public override bool Value { get; } = true;

    public override bool OtherValue => false;

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
