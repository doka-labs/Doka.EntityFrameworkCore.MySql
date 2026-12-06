namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Verifies that EF Core scaffold defaults do not masquerade as application-owned data migrations.
/// </summary>
public sealed class MySqlMigrationBackfillContractTests
{
    /// <summary>
    /// Nullable-to-required scaffolding removes CLR defaults invented by EF Core
    /// while retaining a default explicitly configured in the target model.
    /// </summary>
    [Fact]
    public void Scaffolded_nullability_backfills_require_application_owned_values()
    {
        // Arrange
        using var source = new OptionalBackfillContext(CreateOptions<OptionalBackfillContext>());
        using var target = new RequiredBackfillContext(CreateOptions<RequiredBackfillContext>());

        // Act
        var operations = GetDifferences(source, target);
        var alters = operations
            .OfType<AlterColumnOperation>()
            .ToDictionary(operation => operation.Name, StringComparer.Ordinal);

        // WHY: Record.Exception invokes this callback synchronously before the captured resource is disposed.
        // ReSharper disable once AccessToDisposedClosure
        var countFailure = Record.Exception(() => GenerateSql(target, alters["ImplicitCount"]));

        // WHY: Record.Exception invokes this callback synchronously before the captured resource is disposed.
        // ReSharper disable once AccessToDisposedClosure
        var ownerFailure = Record.Exception(() => GenerateSql(target, alters["ImplicitOwnerId"]));

        // WHY: Record.Exception invokes this callback synchronously before the captured resource is disposed.
        // ReSharper disable once AccessToDisposedClosure
        var documentFailure = Record.Exception(() => GenerateSql(target, alters["ImplicitDocument"]));

        // WHY: Record.Exception invokes this callback synchronously before the captured resource is disposed.
        // ReSharper disable once AccessToDisposedClosure
        var versionFailure = Record.Exception(() => GenerateSql(target, alters["ImplicitVersion"]));
        var explicitSql = JoinSql(GenerateSql(target, alters["ExplicitCount"]));

        // Assert
        Assert.Null(alters["ImplicitCount"].DefaultValue);
        Assert.Null(alters["ImplicitOwnerId"].DefaultValue);
        Assert.Equal(typeof(Guid), alters["ImplicitOwnerId"].ClrType);
        Assert.Equal(typeof(JsonDocument), alters["ImplicitDocument"].ClrType);
        Assert.Equal(typeof(byte[]), alters["ImplicitVersion"].ClrType);
        Assert.Equal(7, alters["ExplicitCount"].DefaultValue);
        AssertRequiresExplicitBackfill(alters["ImplicitCount"]);
        AssertRequiresExplicitBackfill(alters["ImplicitOwnerId"]);
        AssertRequiresExplicitBackfill(alters["ImplicitDocument"]);
        AssertRequiresExplicitBackfill(alters["ImplicitVersion"]);
        Assert.Null(
            alters["ExplicitCount"]
                .FindAnnotation(MySqlAnnotationNames.RequiresExplicitBackfill));

        AssertSqlGenerationRejected(countFailure);
        AssertSqlGenerationRejected(ownerFailure);
        AssertSqlGenerationRejected(documentFailure);
        AssertSqlGenerationRejected(versionFailure);
        Assert.Contains(
            "UPDATE `BackfillRows` SET `ExplicitCount` = 7 WHERE `ExplicitCount` IS NULL;",
            explicitSql,
            StringComparison.Ordinal);
    }

    /// <summary>
    /// Standalone required-column additions require an application backfill;
    /// nullable and explicitly defaulted additions retain normal EF behavior.
    /// </summary>
    [Fact]
    public void Scaffolded_required_column_additions_require_application_owned_values()
    {
        // Arrange
        using var source = new AdditionSourceContext(CreateOptions<AdditionSourceContext>());
        using var target = new AdditionTargetContext(CreateOptions<AdditionTargetContext>());

        // Act
        var operations = GetDifferences(source, target);
        var additions = operations
            .OfType<AddColumnOperation>()
            .ToDictionary(operation => operation.Name, StringComparer.Ordinal);

        // WHY: Record.Exception invokes this callback synchronously before the captured resource is disposed.
        // ReSharper disable once AccessToDisposedClosure
        var countFailure = Record.Exception(() => GenerateSql(target, additions["ImplicitCount"]));

        // WHY: Record.Exception invokes this callback synchronously before the captured resource is disposed.
        // ReSharper disable once AccessToDisposedClosure
        var documentFailure = Record.Exception(() => GenerateSql(target, additions["ImplicitDocument"]));
        var explicitSql = JoinSql(GenerateSql(target, additions["ExplicitCount"]));
        var optionalSql = JoinSql(GenerateSql(target, additions["OptionalCount"]));
        var generatedSql = JoinSql(GenerateSql(target, additions["GeneratedVersion"]));

        // Assert
        Assert.Null(additions["ImplicitCount"].DefaultValue);
        Assert.Equal(7, additions["ExplicitCount"].DefaultValue);
        Assert.True(additions["OptionalCount"].IsNullable);
        Assert.Null(additions["OptionalCount"].DefaultValue);
        Assert.Equal(typeof(JsonDocument), additions["ImplicitDocument"].ClrType);
        Assert.Equal(typeof(byte[]), additions["GeneratedVersion"].ClrType);
        AssertRequiresExplicitBackfill(additions["ImplicitCount"]);
        AssertRequiresExplicitBackfill(additions["ImplicitDocument"]);
        AssertRequiresExplicitBackfill(additions["GeneratedVersion"]);
        Assert.Null(
            additions["ExplicitCount"]
                .FindAnnotation(MySqlAnnotationNames.RequiresExplicitBackfill));

        Assert.Null(
            additions["OptionalCount"]
                .FindAnnotation(MySqlAnnotationNames.RequiresExplicitBackfill));

        AssertSqlGenerationRejected(countFailure);
        AssertSqlGenerationRejected(documentFailure);
        Assert.Contains(
            "DEFAULT 7",
            explicitSql,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "DEFAULT",
            optionalSql,
            StringComparison.OrdinalIgnoreCase);

        Assert.Contains(
            "`GeneratedVersion` timestamp(6)",
            generatedSql,
            StringComparison.Ordinal);
    }

    private static void AssertRequiresExplicitBackfill(
        MigrationOperation operation
    ) => Assert.True(
        operation.FindAnnotation(MySqlAnnotationNames.RequiresExplicitBackfill)
            ?.Value as bool?);

    private static void AssertSqlGenerationRejected(
        Exception? failure
    )
    {
        var exception = Assert.IsType<InvalidOperationException>(failure);

        Assert.Contains("explicit DefaultValue or DefaultValueSql", exception.Message, StringComparison.Ordinal);
        Assert.Contains("application contract", exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("BackfillRows", exception.Message, StringComparison.Ordinal);
    }

    private static IReadOnlyList<MigrationCommand> GenerateSql(
        DbContext target,
        MigrationOperation operation
    ) => target
        .GetService<IMigrationsSqlGenerator>()
        .Generate(
            [operation],
            target.GetService<IDesignTimeModel>()
                .Model);

    private static string JoinSql(
        IReadOnlyList<MigrationCommand> commands
    ) => string.Join("\n", commands.Select(command => command.CommandText));

    private static IReadOnlyList<MigrationOperation> GetDifferences(
        DbContext source,
        DbContext target
    ) => target
        .GetService<IMigrationsModelDiffer>()
        .GetDifferences(
            source
                .GetService<IDesignTimeModel>()
                .Model
                .GetRelationalModel(),
            target
                .GetService<IDesignTimeModel>()
                .Model
                .GetRelationalModel());

    private static DbContextOptions<TContext> CreateOptions<TContext>()
        where TContext : DbContext => MySqlFunctionalTestOptions
        .CreateTransientBuilder<TContext>()
        .UseMySql(
            "Server=localhost;Database=doka;User ID=root;Password=password;",
            MySqlServerVersion.MySql(new Version(8, 4, 0)),
            options => options.DefaultGuidFormat(MySqlGuidFormat.Char36))
        .Options;

    private abstract class BackfillContext : DbContext
    {
        protected BackfillContext(
            DbContextOptions options
        ) : base(options) { }

        protected abstract bool IsRequired { get; }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.SharedTypeEntity<Dictionary<string, object>>(
                "BackfillRow",
                entity =>
                {
                    entity.ToTable("BackfillRows");
                    entity.IndexerProperty<int>("Id");
                    entity.HasKey("Id");

                    if (IsRequired)
                    {
                        entity.IndexerProperty<int>("ImplicitCount");
                        entity
                            .IndexerProperty<int>("ExplicitCount")
                            .HasDefaultValue(7);

                        entity.IndexerProperty<Guid>("ImplicitOwnerId");
                    }
                    else
                    {
                        entity.IndexerProperty<int?>("ImplicitCount");
                        entity.IndexerProperty<int?>("ExplicitCount");
                        entity.IndexerProperty<Guid?>("ImplicitOwnerId");
                    }

                    entity
                        .IndexerProperty<JsonDocument>("ImplicitDocument")
                        .IsRequired(IsRequired);

                    entity
                        .IndexerProperty<byte[]>("ImplicitVersion")
                        .IsRowVersion()
                        .IsRequired(IsRequired);
                });
        }
    }

    private sealed class OptionalBackfillContext : BackfillContext
    {
        public OptionalBackfillContext(
            DbContextOptions<OptionalBackfillContext> options
        ) : base(options) { }

        protected override bool IsRequired => false;
    }

    private sealed class RequiredBackfillContext : BackfillContext
    {
        public RequiredBackfillContext(
            DbContextOptions<RequiredBackfillContext> options
        ) : base(options) { }

        protected override bool IsRequired => true;
    }

    private abstract class AdditionContext : DbContext
    {
        protected AdditionContext(
            DbContextOptions options
        ) : base(options) { }

        protected abstract bool IncludeAdditions { get; }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.SharedTypeEntity<Dictionary<string, object>>(
                "BackfillRow",
                entity =>
                {
                    entity.ToTable("BackfillRows");
                    entity.IndexerProperty<int>("Id");
                    entity.HasKey("Id");

                    if (!IncludeAdditions)
                    {
                        return;
                    }

                    entity.IndexerProperty<int>("ImplicitCount");
                    entity
                        .IndexerProperty<int>("ExplicitCount")
                        .HasDefaultValue(7);

                    entity.IndexerProperty<int?>("OptionalCount");
                    entity
                        .IndexerProperty<JsonDocument>("ImplicitDocument")
                        .IsRequired();

                    entity
                        .IndexerProperty<byte[]>("GeneratedVersion")
                        .IsRowVersion()
                        .IsRequired();
                });
        }
    }

    private sealed class AdditionSourceContext : AdditionContext
    {
        public AdditionSourceContext(
            DbContextOptions<AdditionSourceContext> options
        ) : base(options) { }

        protected override bool IncludeAdditions => false;
    }

    private sealed class AdditionTargetContext : AdditionContext
    {
        public AdditionTargetContext(
            DbContextOptions<AdditionTargetContext> options
        ) : base(options) { }

        protected override bool IncludeAdditions => true;
    }
}
