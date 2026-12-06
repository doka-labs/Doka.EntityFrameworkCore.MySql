namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class FunctionalDatabaseTestGroup : ICollectionFixture<FunctionalDatabaseFixture>
{
    public const string Name = "functional-database";
}
