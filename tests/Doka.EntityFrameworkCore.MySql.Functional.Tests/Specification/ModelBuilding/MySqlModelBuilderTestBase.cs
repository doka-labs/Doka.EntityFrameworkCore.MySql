using Microsoft.EntityFrameworkCore.ModelBuilding;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.ModelBuilding;

/// <summary>
/// Binds every relational model-building contract family to the provider's convention set.
/// The generic and non-generic suites supply the concrete builder API used by each test.
/// </summary>
public abstract class MySqlModelBuilderTestBase : RelationalModelBuilderTest
{
    [Trait("Category", "Spec")]
    public abstract class MySqlNonRelationshipTestBase : RelationalNonRelationshipTestBase,
        IClassFixture<MySqlModelBuilderFixture>
    {
        protected MySqlNonRelationshipTestBase(
            MySqlModelBuilderFixture fixture
        ) : base(fixture) { }
    }

    [Trait("Category", "Spec")]
    public abstract class MySqlComplexTypeTestBase : RelationalComplexTypeTestBase,
        IClassFixture<MySqlModelBuilderFixture>
    {
        protected MySqlComplexTypeTestBase(
            MySqlModelBuilderFixture fixture
        ) : base(fixture) { }

        [Fact]
        public override void Can_set_complex_property_annotation()
        {
            // Arrange
            var modelBuilder = CreateModelBuilder();

            modelBuilder
                .Ignore<IndexedClass>()
                .Entity<ComplexProperties>()
                .Ignore(entity => entity.Customers)
                .ComplexProperty(entity => entity.Customer)
                .HasTypeAnnotation("foo", "bar")
                .HasPropertyAnnotation("foo2", "bar2")
                .Ignore(complex => complex.Details)
                .Ignore(complex => complex.Title)
                .Ignore(complex => complex.Orders);

            var model = modelBuilder.FinalizeModel();

            // Act
            var entityType = model.FindEntityType(typeof(ComplexProperties));

            // Assert
            Assert.NotNull(entityType);

            var complexProperty = Assert.Single(entityType.GetComplexProperties());

            Assert.Equal("bar", complexProperty.ComplexType["foo"]);
            Assert.Equal("bar2", complexProperty["foo2"]);
            Assert.Equal(nameof(ComplexProperties.Customer), complexProperty.Name);
            Assert.Equal(
                @"Customer (Customer)
  ComplexType: ComplexProperties.Customer#Customer
    Properties: "
                + @"
      AlternateKey (Guid) Required MaxLength(16)
      Id (int) Required
      Name (string)
      Notes (List<string>) Element type: string Required",
                complexProperty.ToDebugString(),
                ignoreLineEndingDifferences: true);
        }

        [Fact]
        public override void Can_specify_discriminator_value() => base.Can_specify_discriminator_value();

        // These probes use distinct names because xUnit rejects reactivating the
        // official methods while their same-named generic helper overloads exist.
        [Fact]
        [SpecFrameworkLimitationFact("EFCORE-35613-COMPLEX-TYPE-SHADOW-PROPERTIES")]
        public void Issue_35613_custom_type_value_converter_probe()
            => base.Properties_can_have_custom_type_value_converter_type_set();

        [Fact]
        [SpecFrameworkLimitationFact("EFCORE-35613-COMPLEX-TYPE-SHADOW-PROPERTIES")]
        public void Issue_35613_non_generic_value_converter_probe()
            => base.Properties_can_have_non_generic_value_converter_set();

        [Fact]
        [SpecFrameworkLimitationFact("EFCORE-35613-COMPLEX-TYPE-SHADOW-PROPERTIES")]
        public void Issue_35613_provider_type_probe() => base.Properties_can_have_provider_type_set();
    }

    [Trait("Category", "Spec")]
    public abstract class MySqlComplexCollectionTestBase : RelationalComplexCollectionTestBase,
        IClassFixture<MySqlModelBuilderFixture>
    {
        protected MySqlComplexCollectionTestBase(
            MySqlModelBuilderFixture fixture
        ) : base(fixture) { }

        // These probes use distinct names because xUnit rejects reactivating the
        // official methods while their same-named generic helper overloads exist.
        [Fact]
        [SpecFrameworkLimitationFact("EFCORE-35613-COMPLEX-TYPE-SHADOW-PROPERTIES")]
        public void Issue_35613_custom_type_value_converter_probe()
            => base.Properties_can_have_custom_type_value_converter_type_set();

        [Fact]
        [SpecFrameworkLimitationFact("EFCORE-35613-COMPLEX-TYPE-SHADOW-PROPERTIES")]
        public void Issue_35613_non_generic_value_converter_probe()
            => base.Properties_can_have_non_generic_value_converter_set();

        [Fact]
        [SpecFrameworkLimitationFact("EFCORE-35613-COMPLEX-TYPE-SHADOW-PROPERTIES")]
        public void Issue_35613_provider_type_probe() => base.Properties_can_have_provider_type_set();
    }

    [Trait("Category", "Spec")]
    public abstract class MySqlInheritanceTestBase : RelationalInheritanceTestBase,
        IClassFixture<MySqlModelBuilderFixture>
    {
        protected MySqlInheritanceTestBase(
            MySqlModelBuilderFixture fixture
        ) : base(fixture) { }
    }

    [Trait("Category", "Spec")]
    public abstract class MySqlOneToManyTestBase : RelationalOneToManyTestBase, IClassFixture<MySqlModelBuilderFixture>
    {
        protected MySqlOneToManyTestBase(
            MySqlModelBuilderFixture fixture
        ) : base(fixture) { }
    }

    [Trait("Category", "Spec")]
    public abstract class MySqlManyToOneTestBase : RelationalManyToOneTestBase, IClassFixture<MySqlModelBuilderFixture>
    {
        protected MySqlManyToOneTestBase(
            MySqlModelBuilderFixture fixture
        ) : base(fixture) { }
    }

    [Trait("Category", "Spec")]
    public abstract class MySqlOneToOneTestBase : RelationalOneToOneTestBase, IClassFixture<MySqlModelBuilderFixture>
    {
        protected MySqlOneToOneTestBase(
            MySqlModelBuilderFixture fixture
        ) : base(fixture) { }
    }

    [Trait("Category", "Spec")]
    public abstract class MySqlManyToManyTestBase : RelationalManyToManyTestBase,
        IClassFixture<MySqlModelBuilderFixture>
    {
        protected MySqlManyToManyTestBase(
            MySqlModelBuilderFixture fixture
        ) : base(fixture) { }
    }

    [Trait("Category", "Spec")]
    public abstract class MySqlOwnedTypesTestBase : RelationalOwnedTypesTestBase,
        IClassFixture<MySqlModelBuilderFixture>
    {
        protected MySqlOwnedTypesTestBase(
            MySqlModelBuilderFixture fixture
        ) : base(fixture) { }
    }

    /// <summary>
    /// Supplies the provider conventions and services shared by all model-building suites.
    /// </summary>
    public sealed class MySqlModelBuilderFixture : RelationalModelBuilderFixture
    {
        public override TestHelpers TestHelpers => MySqlTestHelpers.Instance;
    }
}
