using Microsoft.EntityFrameworkCore.TestModels.Northwind;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.BulkUpdates;

/// <summary>
/// Applies MySQL-compatible store types to the official Northwind model.
/// </summary>
public sealed class NorthwindBulkUpdatesMySqlContext : NorthwindRelationalContext
{
    public NorthwindBulkUpdatesMySqlContext(
        DbContextOptions options
    ) : base(options) { }

    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Employee>(builder =>
        {
            builder
                .Property(entity => entity.EmployeeID)
                .HasColumnType("int");

            builder
                .Property(entity => entity.ReportsTo)
                .HasColumnType("int");
        });

        modelBuilder
            .Entity<Customer>()
            .Property(entity => entity.CustomerID)
            .IsFixedLength();

        modelBuilder.Entity<Order>(builder =>
        {
            builder
                .Property(entity => entity.CustomerID)
                .IsFixedLength();

            builder
                .Property(entity => entity.EmployeeID)
                .HasColumnType("int");

            builder
                .Property(entity => entity.OrderDate)
                .HasColumnType("datetime");
        });

        modelBuilder
            .Entity<Product>()
            .Property(entity => entity.UnitsInStock)
            .HasColumnType("smallint");

        modelBuilder.Entity<OrderDetail>(builder =>
        {
            builder
                .Property(entity => entity.Quantity)
                .HasColumnType("smallint");

            builder
                .Property(entity => entity.Discount)
                .HasColumnType("float");
        });
    }
}
