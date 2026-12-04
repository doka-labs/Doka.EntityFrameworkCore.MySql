using Microsoft.EntityFrameworkCore.BulkUpdates;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.BulkUpdates;

/// <summary>
/// MySQL fixture for the official Northwind bulk-update model.
/// </summary>
public sealed class NorthwindBulkUpdatesMySqlFixture<TModelCustomizer>
    : NorthwindBulkUpdatesRelationalFixture<TModelCustomizer>
    where TModelCustomizer : ITestModelCustomizer, new()
{
    protected override ITestStoreFactory TestStoreFactory => MySqlNorthwindBulkUpdatesTestStoreFactory.Instance;

    protected override Type ContextType => typeof(NorthwindBulkUpdatesMySqlContext);
}
