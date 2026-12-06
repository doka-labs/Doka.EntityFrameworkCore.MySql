namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.TestUtilities;

/// <summary>
/// Isolates the bulk-update Northwind model from the query model.
/// </summary>
public sealed class MySqlNorthwindBulkUpdatesTestStoreFactory
    : MySqlNorthwindTestStoreFactory
{
    private const string BulkDatabaseName = "NorthwindBulkUpdates";

    private MySqlNorthwindBulkUpdatesTestStoreFactory() { }

    public static new MySqlNorthwindBulkUpdatesTestStoreFactory Instance { get; } =
        new();

    public override TestStore GetOrCreate(
        string storeName
    ) => MySqlTestStore.GetOrCreate(BulkDatabaseName);
}
