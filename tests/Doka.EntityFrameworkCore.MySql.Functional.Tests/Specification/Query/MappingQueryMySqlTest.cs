using Microsoft.EntityFrameworkCore.TestModels.Northwind;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class MappingQueryMySqlTest : MappingQueryTestBase<MappingQueryMySqlTest.MappingQueryMySqlFixture>
{
    public MappingQueryMySqlTest(
        MappingQueryMySqlFixture fixture
    ) : base(fixture) { }

    public sealed class MappingQueryMySqlFixture : MappingQueryFixtureBase
    {
        protected override ITestStoreFactory TestStoreFactory => MySqlNorthwindTestStoreFactory.Instance;

        protected override bool RecreateStore => true;

        protected override string DatabaseSchema { get; } = null!;

        protected override void OnModelCreating(
            ModelBuilder modelBuilder,
            DbContext context
        )
        {
            base.OnModelCreating(modelBuilder, context);

            modelBuilder.Entity<MappedCustomer>(entity =>
            {
                entity
                    .Property(customer => customer.CompanyName2)
                    .Metadata
                    .SetColumnName("CompanyName");

                entity.Metadata.SetTableName("Customers");
            });
        }

        protected override async Task SeedAsync(
            PoolableDbContext context
        )
        {
            var source = NorthwindData.Instance;

            context
                .Set<MappedCustomer>()
                .AddRange(
                    source.Customers.Select(customer => new MappedCustomer
                    {
                        CustomerID = customer.CustomerID,
                        CompanyName2 = customer.CompanyName,
                    }));

            context
                .Set<MappedEmployee>()
                .AddRange(
                    source.Employees.Select(employee => new MappedEmployee
                    {
                        EmployeeID = employee.EmployeeID,
                        City2 = employee.City,
                    }));

            context
                .Set<MappedOrder>()
                .AddRange(
                    source.Orders.Select(order => new MappedOrder
                    {
                        OrderID = order.OrderID,
                        ShipVia2 = order.ShipVia is null
                            ? null
                            : (ShipVia)order.ShipVia,
                    }));

            await context.SaveChangesAsync();
        }
    }
}
