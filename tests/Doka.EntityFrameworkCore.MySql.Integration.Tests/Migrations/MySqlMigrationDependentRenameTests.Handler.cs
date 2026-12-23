using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>Contains the renames that a custom handler renders one operation at a time.</summary>
public sealed partial class MySqlMigrationDependentRenameTests
{
    /// <summary>Verifies a handled rename before a handled addition of a generated column that reads it.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
        IntegrationDatabaseTarget.MariaDb1011,
        IntegrationDatabaseTarget.MariaDb114,
        IntegrationDatabaseTarget.MariaDb118,
        IntegrationDatabaseTarget.MariaDb123,
    ])]
    [MemberData(nameof(Targets))]
    public async Task RenameColumn_HandlerThenAddsGeneratedColumn_AppliesBoth(
        string target
    )
    {
        // Arrange
        await using var schema = await RenameSchema.CreateAsync(
            target,
            static entity => entity
                .Property<int>("Value")
                .HasColumnName("Old"),
            static entity =>
            {
                entity
                    .Property<int>("Value")
                    .HasColumnName("New");

                entity
                    .Property<int>("Next")
                    .HasComputedColumnSql("`New` + 1", stored: false);
            },
            CancellationToken.None,
            throughHandler: true);

        await schema.ExecuteAsync("INSERT INTO {0} (`Old`) VALUES (1);", CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);
        await schema.ExecuteAsync("INSERT INTO {0} (`New`) VALUES (2);", CancellationToken.None);

        // Assert
        Assert.Equal(["2", "3"], await schema.ReadAsync("`Next`", CancellationToken.None));
    }

    /// <summary>Verifies a handled rename before a handled addition of a column whose default reads it.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
        IntegrationDatabaseTarget.MariaDb1011,
        IntegrationDatabaseTarget.MariaDb114,
        IntegrationDatabaseTarget.MariaDb118,
        IntegrationDatabaseTarget.MariaDb123,
    ])]
    [MemberData(nameof(Targets))]
    public async Task RenameColumn_HandlerThenAddsDefaultExpression_AppliesBoth(
        string target
    )
    {
        // Arrange
        await using var schema = await RenameSchema.CreateAsync(
            target,
            static entity => entity
                .Property<int>("Value")
                .HasColumnName("Old"),
            static entity =>
            {
                entity
                    .Property<int>("Value")
                    .HasColumnName("New");

                entity
                    .Property<int>("Next")
                    .HasDefaultValueSql("(`New` + 1)");
            },
            CancellationToken.None,
            throughHandler: true);

        await schema.ExecuteAsync("INSERT INTO {0} (`Old`) VALUES (1);", CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);
        await schema.ExecuteAsync("INSERT INTO {0} (`New`) VALUES (2);", CancellationToken.None);

        // Assert
        Assert.Equal(["2", "3"], await schema.ReadAsync("`Next`", CancellationToken.None));
    }

    /// <summary>Hides one standard operation from the provider, as an extension package does.</summary>
    private sealed class HandledOperation : MigrationOperation
    {
        public HandledOperation(
            MigrationOperation inner
        )
        {
            Inner = inner;
        }

        public MigrationOperation Inner { get; }
    }

    private sealed class StandardRenderingHandler : IMySqlMigrationOperationHandler
    {
        /// <inheritdoc />
        public string HandlerId => "tests.dependent_rename";

        /// <inheritdoc />
        public Type OperationType => typeof(HandledOperation);

        /// <inheritdoc />
        public MySqlMigrationOperationResult Generate(
            MySqlMigrationOperationContext context
        ) => MySqlMigrationOperationResult.Generated(
            context.RenderStandardOperation(((HandledOperation)context.Operation).Inner),
            "standard_rendering");
    }

    private sealed class HandlerOptionsExtension : IDbContextOptionsExtension
    {
        /// <inheritdoc />
        public DbContextOptionsExtensionInfo Info => field ??= new ExtensionInfo(this);

        /// <inheritdoc />
        public void ApplyServices(
            IServiceCollection services
        ) => services.TryAddEnumerable(
            ServiceDescriptor.Scoped<IMySqlMigrationOperationHandler, StandardRenderingHandler>());

        /// <inheritdoc />
        public void Validate(
            IDbContextOptions options
        ) { }

        private sealed class ExtensionInfo : DbContextOptionsExtensionInfo
        {
            public ExtensionInfo(
                IDbContextOptionsExtension extension
            ) : base(extension) { }

            /// <inheritdoc />
            public override bool IsDatabaseProvider => false;

            /// <inheritdoc />
            public override string LogFragment => "dependent-rename-handler ";

            /// <inheritdoc />
            public override int GetServiceProviderHashCode() => 0;

            /// <inheritdoc />
            public override void PopulateDebugInfo(
                IDictionary<string, string> debugInfo
            ) => debugInfo["Doka:DependentRenameHandler"] = "1";

            /// <inheritdoc />
            public override bool ShouldUseSameServiceProvider(
                DbContextOptionsExtensionInfo other
            ) => other is ExtensionInfo;
        }
    }
}
