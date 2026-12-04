namespace Doka.EntityFrameworkCore.MySql.FunctionalTests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class FunctionalDatabaseTestGroup : ICollectionFixture<FunctionalDatabaseFixture>
{
    public const string Name = "functional-database";
}
