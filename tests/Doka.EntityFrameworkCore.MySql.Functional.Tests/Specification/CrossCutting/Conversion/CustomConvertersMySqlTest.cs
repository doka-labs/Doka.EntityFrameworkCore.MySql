namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Conversion;

/// <summary>
/// Exercises custom value converters across query, update, and materialization paths.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class CustomConvertersMySqlTest : CustomConvertersTestBase<CustomConvertersMySqlTest.MySqlFixture>
{
    public CustomConvertersMySqlTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    public override void Collection_enum_as_string_Contains()
    {
        using var context = CreateContext();
        var role = Roles.Seller;

        var entity = Assert.Single(
            context
                .Set<CollectionEnum>()
                .Where(item => item.Roles.Contains(role)));

        Assert.Equal(1, entity.Id);
    }

    public sealed class MySqlFixture : CustomConvertersFixtureBase, ITestSqlLoggerFactory
    {
        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

        public override bool StrictEquality => false;

        public override bool SupportsAnsi => false;

        public override bool SupportsUnicodeToAnsiConversion => false;

        public override bool SupportsLargeStringComparisons => true;

        public override bool SupportsDecimalComparisons => true;

        public override bool SupportsBinaryKeys => true;

        public override bool PreservesDateTimeKind => false;

        public override DateTime DefaultDateTime => new();

        public TestSqlLoggerFactory TestSqlLoggerFactory => (TestSqlLoggerFactory)ListLoggerFactory;
    }
}
