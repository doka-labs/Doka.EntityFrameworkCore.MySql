using Microsoft.EntityFrameworkCore.TestModels.JsonQuery;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Update;

/// <summary>
/// MySQL fixture for the official JSON update model.
/// </summary>
public sealed class JsonUpdateMySqlFixture : JsonUpdateFixtureBase
{
    private static readonly string[] s_nestedPrimitiveCollectionProperties =
    [
        nameof(JsonEntityAllTypes.TestInt64CollectionCollection),
        nameof(JsonEntityAllTypes.TestDoubleCollectionCollection),
        nameof(JsonEntityAllTypes.TestSingleCollectionCollection),
        nameof(JsonEntityAllTypes.TestBooleanCollectionCollection),
        nameof(JsonEntityAllTypes.TestCharacterCollectionCollection),
        nameof(JsonEntityAllTypes.TestDefaultStringCollectionCollection),
        nameof(JsonEntityAllTypes.TestMaxLengthStringCollectionCollection),
        nameof(JsonEntityAllTypes.TestInt16CollectionCollection),
        nameof(JsonEntityAllTypes.TestInt32CollectionCollection),
        nameof(JsonEntityAllTypes.TestNullableEnumWithIntConverterCollectionCollection),
        nameof(JsonEntityAllTypes.TestNullableInt32CollectionCollection),
        nameof(JsonEntityAllTypes.TestNullableEnumCollectionCollection),
    ];

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

    protected override void OnModelCreating(
        ModelBuilder modelBuilder,
        DbContext context
    )
    {
        base.OnModelCreating(modelBuilder, context);

        // EF Core 10's RelationalModelValidator rejects primitive collections
        // whose element is another primitive collection. The official SQL
        // Server and SQLite fixtures remove the same upstream-only surface.
        var entity = modelBuilder.Entity<JsonEntityAllTypes>();
        var reference = entity.OwnsOne(value => value.Reference);
        var collection = entity.OwnsMany(value => value.Collection);

        foreach (var propertyName in s_nestedPrimitiveCollectionProperties)
        {
            entity.Ignore(propertyName);
            reference.Ignore(propertyName);
            collection.Ignore(propertyName);
        }
    }
}
