namespace Doka.EntityFrameworkCore.MySql.RuntimeSmoke;

public static partial class Program
{
    private static void VerifyMigrationOperationHandlerApi()
    {
        var services = new ServiceCollection();
        services.TryAddEnumerable(
            ServiceDescriptor.Scoped<IMySqlMigrationOperationHandler, RuntimeSmokeMigrationHandler>());

        using var serviceProvider = services.BuildServiceProvider(validateScopes: true);
        using var scope = serviceProvider.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<IMySqlMigrationOperationHandler>();

        if (handler.HandlerId != "runtime_smoke.operation"
            || handler.OperationType != typeof(RuntimeSmokeMigrationOperation))
        {
            throw new InvalidOperationException(
                "The public migration-operation handler registration contract did not round-trip.");
        }

        var consumed = MySqlMigrationOperationResult.Consumed("runtime_smoke_consumed");
        if (consumed.Commands.Count != 0
            || !string.Equals(consumed.OutcomeCode, "runtime_smoke_consumed", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The public commandless migration-operation result contract did not round-trip.");
        }
    }

    [RequiresUnreferencedCode(
        "This smoke resolves EF Core's migrations service graph and executes the public handler SPI.")]
    [RequiresDynamicCode("This smoke resolves EF Core's migrations service graph and executes the public handler SPI.")]
    private static void VerifyMigrationOperationHandlerConformance()
    {
        foreach (var handlersBeforeProvider in new[] { false, true })
        {
            VerifySuccessfulHandlerOrder(RuntimeSmokeHandlerOrder.PrimaryFirst, handlersBeforeProvider);
            VerifySuccessfulHandlerOrder(RuntimeSmokeHandlerOrder.SecondaryFirst, handlersBeforeProvider);
        }

        VerifyExpectedHandlerFailure(
            RuntimeSmokeHandlerOrder.ConflictingId,
            () => new RuntimeSmokeMigrationOperation(),
            MySqlMigrationHandlerFailureCode.DuplicateHandlerId);

        VerifyExpectedHandlerFailure(
            RuntimeSmokeHandlerOrder.ConflictingOperation,
            () => new RuntimeSmokeMigrationOperation(),
            MySqlMigrationHandlerFailureCode.DuplicateOperationOwnership);
    }

    [RequiresUnreferencedCode(
        "This smoke resolves EF Core's migrations service graph and executes the public handler SPI.")]
    [RequiresDynamicCode(
        "This smoke resolves EF Core's migrations service graph and executes the public handler SPI.")]
    private static void VerifySuccessfulHandlerOrder(
        RuntimeSmokeHandlerOrder handlerOrder,
        bool handlersBeforeProvider
    )
    {
        using var context = CreateMigrationContext(handlerOrder, handlersBeforeProvider);
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var handlers = context
            .GetService<IEnumerable<IMySqlMigrationOperationHandler>>()
            .ToArray();

        var primaryHandler = handlers
            .OfType<RuntimeSmokeMigrationHandler>()
            .Single();

        VerifyProviderProducedMetadata(context);

        var commands = generator.Generate(
            [
                new RuntimeSmokeMigrationOperation(),
                new RuntimeSmokeConsumedOperation(),
                new RuntimeSmokeSecondOperation(),
            ],
            context.Model);

        if (commands.Count != 4
            || !string.Equals(
                commands[0]
                    .CommandText
                    .TrimEnd(),
                "SELECT 1;",
                StringComparison.Ordinal)
            || !commands[0].TransactionSuppressed
            || !string.Equals(commands[1].CommandText, "SELECT 2;", StringComparison.Ordinal)
            || commands[1].TransactionSuppressed
            || !string.Equals(
                commands[2].CommandText,
                "SET @runtime_smoke_scope = 1;"
                + "SELECT @runtime_smoke_scope;"
                + "SET @runtime_smoke_scope = NULL;",
                StringComparison.Ordinal)
            || commands[2].TransactionSuppressed
            || !string.Equals(commands[3].CommandText, "SELECT 3;", StringComparison.Ordinal)
            || commands[3].TransactionSuppressed)
        {
            throw new InvalidOperationException(
                "The package-only migration-operation handlers did not preserve dispatch or command boundaries.");
        }

        VerifyProviderCommandFragments(primaryHandler);

        VerifyExpectedHandlerFailure(
            generator,
            context,
            new DerivedRuntimeSmokeMigrationOperation(),
            MySqlMigrationHandlerFailureCode.UnknownOperationType);

        VerifyExpectedHandlerFailure(
            generator,
            context,
            new UnregisteredRuntimeSmokeMigrationOperation(),
            MySqlMigrationHandlerFailureCode.UnknownOperationType);

        if (primaryHandler.LastContext is null)
        {
            throw new InvalidOperationException(
                "The package-only migration-operation handler did not observe its invocation context.");
        }

        try
        {
            _ = primaryHandler.LastContext.RenderStandardOperation(new SqlOperation { Sql = "SELECT 4;" });
        }
        catch (MySqlMigrationOperationHandlerException exception) when (exception.FailureCode
            == MySqlMigrationHandlerFailureCode
                .ContextExpired)
        {
            return;
        }

        throw new InvalidOperationException(
            "The package-only migration-operation context remained usable after handler return.");
    }

    private static void VerifyProviderProducedMetadata(
        RuntimeSmokeMigrationContext context
    )
    {
        var model = context.GetService<IDesignTimeModel>()
            .Model;

        var operations = context
            .GetService<IMigrationsModelDiffer>()
            .GetDifferences(null, model.GetRelationalModel());

        var createTable = operations
            .OfType<CreateTableOperation>()
            .Single(operation => operation.Name == "RuntimeSmokeMetadataEntries");

        var id = createTable.Columns.Single(column => column.Name == nameof(RuntimeSmokeMetadataEntry.Id));
        var reference =
            createTable.Columns.Single(column => column.Name == nameof(RuntimeSmokeMetadataEntry.Reference));

        var binaryReference =
            createTable.Columns.Single(column => column.Name == nameof(RuntimeSmokeMetadataEntry.BinaryReference));

        var clientReference =
            createTable.Columns.Single(column => column.Name == nameof(RuntimeSmokeMetadataEntry.ClientReference));

        var manualReference =
            createTable.Columns.Single(column => column.Name == nameof(RuntimeSmokeMetadataEntry.ManualReference));

        var index = operations
            .OfType<CreateIndexOperation>()
            .Single(operation => operation.Table == "RuntimeSmokeMetadataEntries");

        if (id.GetMySqlMigrationMetadata()
                .ValueGenerationStrategy
            != MySqlValueGenerationStrategy.AutoIncrement
            || reference.GetMySqlMigrationMetadata()
                .GuidFormat
            != MySqlGuidFormat.Char36
            || binaryReference.GetMySqlMigrationMetadata()
                .GuidFormat
            != MySqlGuidFormat.Binary16
            || clientReference.GetMySqlMigrationMetadata()
                .GuidFormat
            != MySqlGuidFormat.Binary16
            || clientReference.GetMySqlMigrationMetadata()
                .ValueGenerationStrategy
            != MySqlValueGenerationStrategy.ClientGuid
            || manualReference.GetMySqlMigrationMetadata()
                .GuidFormat
            != MySqlGuidFormat.Char36
            || manualReference.GetMySqlMigrationMetadata()
                .ValueGenerationStrategy
            != MySqlValueGenerationStrategy.None
            || index.GetMySqlMigrationMetadata()
                .IndexPrefixLengths is not { } prefixLengths
            || !prefixLengths.SequenceEqual([16, 0]))
        {
            throw new InvalidOperationException(
                "The package-only consumer did not observe provider-produced typed migration metadata.");
        }
    }

    private static void VerifyProviderCommandFragments(
        RuntimeSmokeMigrationHandler handler
    )
    {
        var ordinary = handler.LastOrdinaryCommand
            ?? throw new InvalidOperationException("The ordinary provider baseline command was not captured.");

        var ordinaryFragment = ordinary.Fragments.Single();
        if (ordinaryFragment.Kind != MySqlMigrationCommandFragmentKind.Body
            || !ordinaryFragment.CommandText.Span.SequenceEqual(ordinary.CommandText))
        {
            throw new InvalidOperationException(
                "The package-only provider baseline did not expose one exact body fragment.");
        }

        var scoped = handler.LastScopedCommand
            ?? throw new InvalidOperationException("The scoped provider baseline command was not captured.");

        var expectedKinds = new[]
        {
            MySqlMigrationCommandFragmentKind.Setup,
            MySqlMigrationCommandFragmentKind.Setup,
            MySqlMigrationCommandFragmentKind.Body,
            MySqlMigrationCommandFragmentKind.Cleanup,
        };

        if (!scoped
                .Fragments
                .Select(fragment => fragment.Kind)
                .SequenceEqual(expectedKinds)
            || !string.Equals(
                scoped.CommandText,
                string.Concat(scoped.Fragments.Select(fragment => fragment.CommandText.ToString())),
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The package-only provider baseline did not expose the exact structured scope.");
        }

        if (handler.LastOpaqueCommand is null
            || handler.LastOpaqueCommand.Fragments.Count != 0)
        {
            throw new InvalidOperationException(
                "A package-only handler-authored command was incorrectly assigned provider semantics.");
        }

        var handlerScoped = handler.LastHandlerScopedCommand
            ?? throw new InvalidOperationException("The handler-authored scope was not captured.");

        if (!handlerScoped
                .Fragments
                .Select(fragment => fragment.Kind)
                .SequenceEqual(
                [
                    MySqlMigrationCommandFragmentKind.Setup,
                    MySqlMigrationCommandFragmentKind.Body,
                    MySqlMigrationCommandFragmentKind.Cleanup,
                ])
            || !string.Equals(
                handlerScoped.CommandText,
                string.Concat(handlerScoped.Fragments.Select(fragment => fragment.CommandText.ToString())),
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The package-only handler scope did not preserve its validated execution roles.");
        }
    }

    [RequiresUnreferencedCode(
        "This smoke resolves EF Core's migrations service graph and executes the public handler SPI.")]
    [RequiresDynamicCode(
        "This smoke resolves EF Core's migrations service graph and executes the public handler SPI.")]
    private static RuntimeSmokeMigrationContext CreateMigrationContext(
        RuntimeSmokeHandlerOrder handlerOrder,
        bool handlersBeforeProvider = false
    )
    {
        var optionsBuilder = new DbContextOptionsBuilder<RuntimeSmokeMigrationContext>();
        var handlerExtension = new RuntimeSmokeMigrationHandlerOptionsExtension(handlerOrder);
        if (handlersBeforeProvider)
        {
            ((IDbContextOptionsBuilderInfrastructure)optionsBuilder).AddOrUpdateExtension(handlerExtension);
        }

        optionsBuilder.UseMySql("Server=localhost;Database=runtime_smoke;User ID=root;Password=unused;", s_mySql84);
        if (!handlersBeforeProvider)
        {
            ((IDbContextOptionsBuilderInfrastructure)optionsBuilder).AddOrUpdateExtension(handlerExtension);
        }

        return new RuntimeSmokeMigrationContext(optionsBuilder.Options);
    }

    [RequiresUnreferencedCode(
        "This smoke resolves EF Core's migrations service graph and executes the public handler SPI.")]
    [RequiresDynamicCode(
        "This smoke resolves EF Core's migrations service graph and executes the public handler SPI.")]
    private static void VerifyExpectedHandlerFailure(
        RuntimeSmokeHandlerOrder handlerOrder,
        Func<MigrationOperation> operationFactory,
        MySqlMigrationHandlerFailureCode expectedFailureCode
    )
    {
        try
        {
            using var context = CreateMigrationContext(handlerOrder);
            var generator = context.GetService<IMigrationsSqlGenerator>();
            _ = generator.Generate([operationFactory()], context.Model);
        }
        catch (MySqlMigrationOperationHandlerException exception) when (exception.FailureCode == expectedFailureCode)
        {
            return;
        }

        throw new InvalidOperationException(
            $"The package-only migration-operation handler did not fail with {expectedFailureCode}.");
    }

    private static void VerifyExpectedHandlerFailure(
        IMigrationsSqlGenerator generator,
        DbContext context,
        MigrationOperation operation,
        MySqlMigrationHandlerFailureCode expectedFailureCode
    )
    {
        try
        {
            _ = generator.Generate([operation], context.Model);
        }
        catch (MySqlMigrationOperationHandlerException exception) when (exception.FailureCode == expectedFailureCode)
        {
            return;
        }

        throw new InvalidOperationException(
            $"The package-only migration-operation handler did not fail with {expectedFailureCode}.");
    }

    private static void AddHandler<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] THandler>(
        IServiceCollection services
    )
        where THandler : class, IMySqlMigrationOperationHandler => services.TryAddEnumerable(
        ServiceDescriptor.Scoped<IMySqlMigrationOperationHandler, THandler>());
}
