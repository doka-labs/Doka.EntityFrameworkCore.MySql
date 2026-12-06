namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

/// <summary>
/// Activates value-converter-aware primitive collection parameter serialization,
/// which passes on every supported provider target.
/// </summary>
public sealed partial class NonSharedPrimitiveCollectionsQueryMySqlTest
{
    [Fact]
    public override Task Parameter_with_inferred_value_converter() => base.Parameter_with_inferred_value_converter();
}
