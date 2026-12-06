namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Tracking;

/// <summary>
/// Activates upstream-skipped complex-collection operations that the provider matrix
/// proves are supported without provider-specific behavior.
/// </summary>
public sealed partial class ComplexTypesTrackingMySqlTest
{
    [Theory]
    [InheritedTheoryData]
    public override void Can_remove_from_complex_record_collection_with_nested_complex_collection(
        bool trackFromQuery
    ) => base.Can_remove_from_complex_record_collection_with_nested_complex_collection(trackFromQuery);

    [Theory]
    [InheritedTheoryData]
    public override void Can_remove_from_complex_record_field_collection_with_nested_complex_collection(
        bool trackFromQuery
    ) => base.Can_remove_from_complex_record_field_collection_with_nested_complex_collection(trackFromQuery);
}
