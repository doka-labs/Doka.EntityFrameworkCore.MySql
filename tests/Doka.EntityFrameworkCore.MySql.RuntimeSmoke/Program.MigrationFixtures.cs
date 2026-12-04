namespace Doka.EntityFrameworkCore.MySql.RuntimeSmoke;

public static partial class Program
{
    private class RuntimeSmokeMigrationOperation : MigrationOperation;

    private sealed class DerivedRuntimeSmokeMigrationOperation : RuntimeSmokeMigrationOperation;

    private sealed class RuntimeSmokeSecondOperation : MigrationOperation;

    private sealed class RuntimeSmokeConsumedOperation : MigrationOperation;

    private sealed class UnregisteredRuntimeSmokeMigrationOperation : MigrationOperation;

    private sealed class RuntimeSmokeMigrationHandler : IMySqlMigrationOperationHandler
    {
        public MySqlMigrationOperationContext? LastContext { get; private set; }

        public MySqlMigrationCommandSpec? LastHandlerScopedCommand { get; private set; }

        public MySqlMigrationCommandSpec? LastOpaqueCommand { get; private set; }

        public MySqlMigrationCommandSpec? LastOrdinaryCommand { get; private set; }

        public MySqlMigrationCommandSpec? LastScopedCommand { get; private set; }
        public string HandlerId => "runtime_smoke.operation";

        public Type OperationType => typeof(RuntimeSmokeMigrationOperation);

        public MySqlMigrationOperationResult Generate(
            MySqlMigrationOperationContext context
        )
        {
            LastContext = context;
            if (context.Metadata.GuidFormat is not null
                || context.Metadata.ValueGenerationStrategy is not null
                || context.Metadata.IndexPrefixLengths is not null)
            {
                throw new InvalidOperationException(
                    "The package-only handler observed provider metadata on an unannotated custom operation.");
            }

            var baseline = context.RenderStandardOperation(
                new SqlOperation
                {
                    Sql = "SELECT 1;",
                    SuppressTransaction = true,
                });

            var scopedBaseline = context.RenderStandardOperation(
                new AddColumnOperation
                {
                    Table = "RuntimeSmokeEntries",
                    Name = "Description",
                    ClrType = typeof(string),
                    ColumnType = "varchar(64)",
                    IsNullable = true,
                    Comment = "path\\segment",
                });

            var opaqueCommand = MySqlMigrationCommandSpec.Create("SELECT 2;");
            var handlerScopedCommand = MySqlMigrationCommandSpec.CreateScoped(
                ["SET @runtime_smoke_scope = 1;"],
                "SELECT @runtime_smoke_scope;",
                ["SET @runtime_smoke_scope = NULL;"]);

            LastOrdinaryCommand = baseline.Single();
            LastScopedCommand = scopedBaseline.Single();
            LastOpaqueCommand = opaqueCommand;
            LastHandlerScopedCommand = handlerScopedCommand;

            return MySqlMigrationOperationResult.Generated(
                baseline
                    .Append(opaqueCommand)
                    .Append(handlerScopedCommand),
                "runtime_smoke");
        }
    }

    private sealed class RuntimeSmokeSecondHandler : IMySqlMigrationOperationHandler
    {
        public string HandlerId => "runtime_smoke.second";

        public Type OperationType => typeof(RuntimeSmokeSecondOperation);

        public MySqlMigrationOperationResult Generate(
            MySqlMigrationOperationContext context
        ) => MySqlMigrationOperationResult.Generated([MySqlMigrationCommandSpec.Create("SELECT 3;")], "runtime_smoke");
    }

    private sealed class RuntimeSmokeConsumedHandler : IMySqlMigrationOperationHandler
    {
        public string HandlerId => "runtime_smoke.consumed";

        public Type OperationType => typeof(RuntimeSmokeConsumedOperation);

        public MySqlMigrationOperationResult Generate(
            MySqlMigrationOperationContext context
        ) => MySqlMigrationOperationResult.Consumed("runtime_smoke_consumed");
    }

    private sealed class RuntimeSmokeDuplicateIdHandler : IMySqlMigrationOperationHandler
    {
        public string HandlerId => "runtime_smoke.operation";

        public Type OperationType => typeof(UnregisteredRuntimeSmokeMigrationOperation);

        public MySqlMigrationOperationResult Generate(
            MySqlMigrationOperationContext context
        ) => throw new InvalidOperationException("A conflicting package-only handler must never be selected.");
    }

    private sealed class RuntimeSmokeDuplicateOperationHandler : IMySqlMigrationOperationHandler
    {
        public string HandlerId => "runtime_smoke.duplicate_operation";

        public Type OperationType => typeof(RuntimeSmokeMigrationOperation);

        public MySqlMigrationOperationResult Generate(
            MySqlMigrationOperationContext context
        ) => throw new InvalidOperationException("A conflicting package-only handler must never be selected.");
    }

    private sealed class RuntimeSmokeMigrationContext : DbContext
    {
        [RequiresUnreferencedCode(
            "This smoke resolves EF Core's migrations service graph and executes the public handler SPI.")]
        [RequiresDynamicCode(
            "This smoke resolves EF Core's migrations service graph and executes the public handler SPI.")]
        public RuntimeSmokeMigrationContext(
            DbContextOptions<RuntimeSmokeMigrationContext> options
        ) : base(options) { }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<RuntimeSmokeMetadataEntry>(entity =>
            {
                entity.ToTable("RuntimeSmokeMetadataEntries");
                entity.HasKey(entry => entry.Id);
                entity
                    .Property(entry => entry.Reference)
                    .HasMySqlGuidFormat(MySqlGuidFormat.Char36);

                entity
                    .Property(entry => entry.BinaryReference)
                    .HasMySqlGuidFormat(MySqlGuidFormat.Binary16);

                entity
                    .Property(entry => entry.ClientReference)
                    .HasMySqlGuidFormat(MySqlGuidFormat.Binary16)
                    .UseMySqlClientGuidValueGeneration();

                entity
                    .Property(entry => entry.ManualReference)
                    .HasMySqlGuidFormat(MySqlGuidFormat.Char36)
                    .HasMySqlValueGenerationStrategy(MySqlValueGenerationStrategy.None);

                entity
                    .Property(entry => entry.Name)
                    .HasMaxLength(64);

                entity
                    .Property(entry => entry.Code)
                    .HasMaxLength(64);

                entity
                    .HasIndex(
                        nameof(RuntimeSmokeMetadataEntry.Name),
                        nameof(RuntimeSmokeMetadataEntry.Code))
                    .HasPrefixLength(16, 0);
            });
        }
    }

    private sealed class RuntimeSmokeMetadataEntry
    {
        public int Id { get; set; }

        public Guid Reference { get; set; }

        public Guid BinaryReference { get; set; }

        public Guid ClientReference { get; set; }

        public Guid ManualReference { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Code { get; set; } = string.Empty;
    }

    private sealed class RuntimeSmokeMigrationHandlerOptionsExtension : IDbContextOptionsExtension
    {
        private readonly RuntimeSmokeHandlerOrder _handlerOrder;
        private DbContextOptionsExtensionInfo? _info;

        public RuntimeSmokeMigrationHandlerOptionsExtension(
            RuntimeSmokeHandlerOrder handlerOrder
        )
        {
            _handlerOrder = handlerOrder;
        }

        public DbContextOptionsExtensionInfo Info => _info ??= new ExtensionInfo(this);

        public void ApplyServices(
            IServiceCollection services
        )
        {
            if (_handlerOrder == RuntimeSmokeHandlerOrder.SecondaryFirst)
            {
                AddHandler<RuntimeSmokeSecondHandler>(services);
                AddHandler<RuntimeSmokeConsumedHandler>(services);
                AddHandler<RuntimeSmokeMigrationHandler>(services);
                return;
            }

            AddHandler<RuntimeSmokeMigrationHandler>(services);
            AddHandler<RuntimeSmokeConsumedHandler>(services);
            AddHandler<RuntimeSmokeSecondHandler>(services);
            if (_handlerOrder == RuntimeSmokeHandlerOrder.ConflictingId)
            {
                AddHandler<RuntimeSmokeDuplicateIdHandler>(services);
            }
            else if (_handlerOrder == RuntimeSmokeHandlerOrder.ConflictingOperation)
            {
                AddHandler<RuntimeSmokeDuplicateOperationHandler>(services);
            }
        }

        public void Validate(
            IDbContextOptions options
        ) { }

        private sealed class ExtensionInfo : DbContextOptionsExtensionInfo
        {
            private readonly RuntimeSmokeMigrationHandlerOptionsExtension _extension;

            public ExtensionInfo(
                RuntimeSmokeMigrationHandlerOptionsExtension extension
            ) : base(extension)
            {
                _extension = extension;
            }

            public override bool IsDatabaseProvider => false;

            public override string LogFragment => $"migration-handler=runtime-smoke:{_extension._handlerOrder} ";

            public override int GetServiceProviderHashCode() => HashCode.Combine(
                typeof(RuntimeSmokeMigrationHandler),
                _extension._handlerOrder);

            public override void PopulateDebugInfo(
                IDictionary<string, string> debugInfo
            ) => debugInfo["DokaMySqlMigrationHandler:runtime-smoke"] = _extension._handlerOrder.ToString();

            public override bool ShouldUseSameServiceProvider(
                DbContextOptionsExtensionInfo other
            ) => other is ExtensionInfo extensionInfo
                && extensionInfo._extension._handlerOrder == _extension._handlerOrder;
        }
    }

    private enum RuntimeSmokeHandlerOrder
    {
        PrimaryFirst,
        SecondaryFirst,
        ConflictingId,
        ConflictingOperation,
    }
}
