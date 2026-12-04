namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.TestUtilities;

/// <summary>
/// Northwind-fixture test-store factory. Pins the database name so the spec suite reuses the same
/// schema across query-shape variants rather than creating one per fixture instance, which keeps
/// the Northwind seed cost amortized across the suite.
/// </summary>
public class MySqlNorthwindTestStoreFactory : MySqlTestStoreFactory
{
    public const string DatabaseName = "Northwind";

    protected MySqlNorthwindTestStoreFactory() { }

    public static new MySqlNorthwindTestStoreFactory Instance { get; } = new();

    public override TestStore GetOrCreate(
        string storeName
    ) => MySqlTestStore.GetOrCreate(DatabaseName);
}
