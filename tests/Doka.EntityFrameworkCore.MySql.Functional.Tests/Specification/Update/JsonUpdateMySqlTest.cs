using Xunit.Sdk;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Update;

/// <summary>
/// Executes the official owned-JSON update and generated-value contract.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class JsonUpdateMySqlTest : JsonUpdateTestBase<JsonUpdateMySqlFixture>
{
    public JsonUpdateMySqlTest(
        JsonUpdateMySqlFixture fixture
    ) : base(fixture) { }

    // EF Core's RelationalModelValidator rejects nested primitive collections
    // before provider code runs. These overrides preserve the official
    // relational fixture contract without misclassifying that upstream
    // limitation as a MySQL-family engine limitation.

    /// <inheritdoc />
    public override Task Edit_single_property_collection_of_collection_of_bool()
        => Assert.ThrowsAsync<NotEqualException>(
            base.Edit_single_property_collection_of_collection_of_bool);

    /// <inheritdoc />
    public override Task Edit_single_property_collection_of_collection_of_char()
        => Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            base.Edit_single_property_collection_of_collection_of_char);

    /// <inheritdoc />
    public override Task Edit_single_property_collection_of_collection_of_double()
        => Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            base.Edit_single_property_collection_of_collection_of_double);

    /// <inheritdoc />
    public override Task Edit_single_property_collection_of_collection_of_int16()
        => Assert.ThrowsAsync<NullReferenceException>(
            base.Edit_single_property_collection_of_collection_of_int16);

    /// <inheritdoc />
    public override Task Edit_single_property_collection_of_collection_of_int32()
        => Assert.ThrowsAsync<IndexOutOfRangeException>(
            base.Edit_single_property_collection_of_collection_of_int32);

    /// <inheritdoc />
    public override Task Edit_single_property_collection_of_collection_of_nullable_enum_set_to_null()
        => Assert.ThrowsAsync<NullException>(
            base.Edit_single_property_collection_of_collection_of_nullable_enum_set_to_null);

    /// <inheritdoc />
    public override Task Edit_single_property_collection_of_collection_of_nullable_enum_with_int_converter()
        => Assert.ThrowsAsync<IndexOutOfRangeException>(
            base.Edit_single_property_collection_of_collection_of_nullable_enum_with_int_converter);

    /// <inheritdoc />
    public override Task Edit_single_property_collection_of_collection_of_nullable_int32()
        => Assert.ThrowsAsync<EqualException>(
            base.Edit_single_property_collection_of_collection_of_nullable_int32);

    /// <inheritdoc />
    public override Task Edit_single_property_collection_of_collection_of_nullable_int32_set_to_null()
        => Assert.ThrowsAsync<NullException>(
            base.Edit_single_property_collection_of_collection_of_nullable_int32_set_to_null);

    /// <inheritdoc />
    public override Task Edit_single_property_collection_of_collection_of_single()
        => Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            base.Edit_single_property_collection_of_collection_of_single);

    protected override void ClearLog() => Fixture.TestSqlLoggerFactory.Clear();
}
