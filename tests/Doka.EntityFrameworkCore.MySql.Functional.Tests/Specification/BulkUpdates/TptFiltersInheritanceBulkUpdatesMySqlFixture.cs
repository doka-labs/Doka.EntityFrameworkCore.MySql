namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.BulkUpdates;

/// <summary>
/// MySQL fixture for filtered TPT bulk updates.
/// </summary>
public sealed class TptFiltersInheritanceBulkUpdatesMySqlFixture
    : TptInheritanceBulkUpdatesMySqlFixture
{
    protected override string StoreName => "TptFiltersInheritanceBulkUpdatesMySql";

    public override bool EnableFilters => true;
}
