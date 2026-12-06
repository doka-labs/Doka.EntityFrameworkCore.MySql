namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.BulkUpdates;

/// <summary>
/// MySQL fixture for filtered TPC bulk updates.
/// </summary>
public sealed class TpcFiltersInheritanceBulkUpdatesMySqlFixture
    : TpcInheritanceBulkUpdatesMySqlFixture
{
    protected override string StoreName => "TpcFiltersInheritanceBulkUpdatesMySql";

    public override bool EnableFilters => true;
}
