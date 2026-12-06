namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

public sealed partial class MySqlNetTopologySuiteScaffoldingAndMigrationsTests
{
    private static ServiceProvider CreateDesignTimeServiceProvider(
        DatabaseModel databaseModel,
        string detectedServerVersionText,
        bool includeNetTopologySuite,
        ILoggerFactory? loggerFactory
    )
    {
        var services = new ServiceCollection();

        // WHY: The design-time service registration takes EF Core's internal operation reporter.
#pragma warning disable EF1001
        var reporter = new OperationReporter(new OperationReportHandler(_ => { }, _ => { }, _ => { }, _ => { }));
#pragma warning restore EF1001

        services.AddEntityFrameworkDesignTimeServices(reporter, () => new ServiceCollection().BuildServiceProvider());
        services.AddEntityFrameworkDokaMySqlDesignTime();

        if (includeNetTopologySuite)
        {
            services.AddEntityFrameworkDokaMySqlNetTopologySuite();
        }

        if (loggerFactory is not null)
        {
            services.AddSingleton(loggerFactory);
        }

        services.AddSingleton<IDatabaseModelFactory>(serviceProvider => new StubDatabaseModelFactory(
            databaseModel,
            detectedServerVersionText,
            serviceProvider.GetRequiredService<MySqlScaffoldingContext>()));

        return services.BuildServiceProvider(validateScopes: true);
    }

    private static ServiceProvider CreateFailingDesignTimeServiceProvider(
        bool cancel
    )
    {
        var services = new ServiceCollection();

        // WHY: The design-time service registration takes EF Core's internal operation reporter.
#pragma warning disable EF1001
        var reporter = new OperationReporter(new OperationReportHandler(_ => { }, _ => { }, _ => { }, _ => { }));
#pragma warning restore EF1001

        services.AddEntityFrameworkDesignTimeServices(
            reporter,
            () => new ServiceCollection().BuildServiceProvider());

        services.AddEntityFrameworkDokaMySqlDesignTime();
        services.AddSingleton<IDatabaseModelFactory>(serviceProvider =>
            new FailingStubDatabaseModelFactory(
                serviceProvider.GetRequiredService<MySqlScaffoldingContext>(),
                cancel));

        return services.BuildServiceProvider(validateScopes: true);
    }

    private static ServiceProvider CreateConcurrentDesignTimeServiceProvider(
        Barrier databaseModelBoundary,
        Barrier providerCodeBoundary
    )
    {
        var services = new ServiceCollection();

        // WHY: The design-time service registration takes EF Core's internal operation reporter.
#pragma warning disable EF1001
        var reporter = new OperationReporter(new OperationReportHandler(_ => { }, _ => { }, _ => { }, _ => { }));
#pragma warning restore EF1001

        services.AddEntityFrameworkDesignTimeServices(
            reporter,
            () => new ServiceCollection().BuildServiceProvider());

        services.AddEntityFrameworkDokaMySqlDesignTime();
        services.AddEntityFrameworkDokaMySqlNetTopologySuite();
        services.AddSingleton<IDatabaseModelFactory>(serviceProvider =>
            new ConcurrentStubDatabaseModelFactory(
                CreateSpatialDatabaseModel(),
                CreateNonSpatialDatabaseModel(),
                serviceProvider.GetRequiredService<MySqlScaffoldingContext>(),
                databaseModelBoundary));

        EfCoreServiceDecorator
            .Decorate<IProviderConfigurationCodeGenerator, SynchronizingProviderConfigurationCodeGenerator>(
                services,
                (inner, serviceProvider) => new SynchronizingProviderConfigurationCodeGenerator(
                    inner,
                    serviceProvider.GetRequiredService<ProviderCodeGeneratorDependencies>(),
                    providerCodeBoundary));

        return services.BuildServiceProvider(validateScopes: true);
    }

    private static DatabaseModel CreateSpatialDatabaseModel()
    {
        var databaseModel = new DatabaseModel
        {
            DatabaseName = "phase3",
            Collation = "utf8mb4_0900_ai_ci",
        };

        var table = new DatabaseTable
        {
            Database = databaseModel,
            Name = "spatial_feature",
        };

        databaseModel.Tables.Add(table);

        var idColumn = new DatabaseColumn
        {
            Table = table,
            Name = "Id",
            StoreType = "int",
            IsNullable = false,
            ValueGenerated = ValueGenerated.OnAdd,
        };

        var locationColumn = new DatabaseColumn
        {
            Table = table,
            Name = "Location",
            StoreType = "point",
            IsNullable = false,
        };

        locationColumn.SetAnnotation(MySqlAnnotationNames.SpatialReferenceSystemId, 4326);

        table.Columns.Add(idColumn);
        table.Columns.Add(locationColumn);

        table.PrimaryKey = new DatabasePrimaryKey
        {
            Table = table,
            Name = "PK_spatial_feature",
            Columns = { idColumn },
        };

        var spatialIndex = new DatabaseIndex
        {
            Table = table,
            Name = "IX_spatial_feature_Location",
        };

        spatialIndex.Columns.Add(locationColumn);
        spatialIndex.SetAnnotation(MySqlAnnotationNames.SpatialIndex, true);
        table.Indexes.Add(spatialIndex);

        return databaseModel;
    }

    private static DatabaseModel CreateNonSpatialDatabaseModel()
    {
        var databaseModel = new DatabaseModel
        {
            DatabaseName = "plain_mariadb",
            Collation = "utf8mb4_general_ci",
        };

        var table = new DatabaseTable
        {
            Database = databaseModel,
            Name = "plain_feature",
        };

        var idColumn = new DatabaseColumn
        {
            Table = table,
            Name = "Id",
            StoreType = "int",
            IsNullable = false,
            ValueGenerated = ValueGenerated.OnAdd,
        };

        databaseModel.Tables.Add(table);
        table.Columns.Add(idColumn);
        table.PrimaryKey = new DatabasePrimaryKey
        {
            Table = table,
            Name = "PK_plain_feature",
            Columns = { idColumn },
        };

        return databaseModel;
    }

    private static void WaitAt(
        Barrier boundary,
        string boundaryName
    )
    {
        if (!boundary.SignalAndWait(TimeSpan.FromSeconds(10)))
        {
            throw new TimeoutException(
                $"Concurrent scaffolding did not reach the '{boundaryName}' boundary.");
        }
    }

    private sealed class StubDatabaseModelFactory : IDatabaseModelFactory
    {
        private readonly DatabaseModel _databaseModel;
        private readonly string _detectedServerVersionText;
        private readonly MySqlScaffoldingContext _scaffoldingContext;

        public StubDatabaseModelFactory(
            DatabaseModel databaseModel,
            string detectedServerVersionText,
            MySqlScaffoldingContext scaffoldingContext
        )
        {
            _databaseModel = databaseModel ?? throw new ArgumentNullException(nameof(databaseModel));
            _detectedServerVersionText = detectedServerVersionText
                ?? throw new ArgumentNullException(nameof(detectedServerVersionText));

            _scaffoldingContext = scaffoldingContext ?? throw new ArgumentNullException(nameof(scaffoldingContext));
        }

        public DatabaseModel Create(
            string connectionString,
            DatabaseModelFactoryOptions options
        )
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
            ArgumentNullException.ThrowIfNull(options);

            _scaffoldingContext.Begin();
            _scaffoldingContext.SetDetectedServerVersionText(_detectedServerVersionText);

            return _databaseModel;
        }

        public DatabaseModel Create(
            DbConnection connection,
            DatabaseModelFactoryOptions options
        )
        {
            ArgumentNullException.ThrowIfNull(connection);
            ArgumentNullException.ThrowIfNull(options);

            _scaffoldingContext.Begin();
            _scaffoldingContext.SetDetectedServerVersionText(_detectedServerVersionText);

            return _databaseModel;
        }
    }

    private sealed class ConcurrentStubDatabaseModelFactory : IDatabaseModelFactory
    {
        private readonly Barrier _databaseModelBoundary;
        private readonly DatabaseModel _nonSpatialModel;
        private readonly MySqlScaffoldingContext _scaffoldingContext;
        private readonly DatabaseModel _spatialModel;

        public ConcurrentStubDatabaseModelFactory(
            DatabaseModel spatialModel,
            DatabaseModel nonSpatialModel,
            MySqlScaffoldingContext scaffoldingContext,
            Barrier databaseModelBoundary
        )
        {
            _spatialModel = spatialModel ?? throw new ArgumentNullException(nameof(spatialModel));
            _nonSpatialModel = nonSpatialModel ?? throw new ArgumentNullException(nameof(nonSpatialModel));
            _scaffoldingContext = scaffoldingContext
                ?? throw new ArgumentNullException(nameof(scaffoldingContext));

            _databaseModelBoundary = databaseModelBoundary
                ?? throw new ArgumentNullException(nameof(databaseModelBoundary));
        }

        public DatabaseModel Create(
            string connectionString,
            DatabaseModelFactoryOptions options
        )
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
            ArgumentNullException.ThrowIfNull(options);

            var databaseName = new MySqlConnectionStringBuilder(connectionString).Database;
            var operation = databaseName switch
            {
                "spatial_mysql" => (_spatialModel, "8.4.6"),
                "plain_mariadb" => (_nonSpatialModel, "11.8.2-MariaDB"),
                _ => throw new InvalidOperationException(
                    $"Unexpected concurrent scaffolding database '{databaseName}'."),
            };

            _scaffoldingContext.Begin();
            _scaffoldingContext.SetDetectedServerVersionText(operation.Item2);
            WaitAt(_databaseModelBoundary, "database-model");

            return operation.Item1;
        }

        public DatabaseModel Create(
            DbConnection connection,
            DatabaseModelFactoryOptions options
        )
        {
            ArgumentNullException.ThrowIfNull(connection);

            return Create(connection.ConnectionString, options);
        }
    }

    private sealed class FailingStubDatabaseModelFactory : IDatabaseModelFactory
    {
        private readonly bool _cancel;
        private readonly MySqlScaffoldingContext _scaffoldingContext;

        public FailingStubDatabaseModelFactory(
            MySqlScaffoldingContext scaffoldingContext,
            bool cancel
        )
        {
            _scaffoldingContext = scaffoldingContext
                ?? throw new ArgumentNullException(nameof(scaffoldingContext));

            _cancel = cancel;
        }

        public DatabaseModel Create(
            string connectionString,
            DatabaseModelFactoryOptions options
        )
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
            ArgumentNullException.ThrowIfNull(options);

            _scaffoldingContext.Begin();
            _scaffoldingContext.SetDetectedServerVersionText("8.4.6");

            throw _cancel
                ? new OperationCanceledException("Scaffolding was cancelled by the test operation.")
                : new InvalidOperationException("Scaffolding failed in the test database-model factory.");
        }

        public DatabaseModel Create(
            DbConnection connection,
            DatabaseModelFactoryOptions options
        )
        {
            ArgumentNullException.ThrowIfNull(connection);

            return Create(connection.ConnectionString, options);
        }
    }

    private sealed class SynchronizingProviderConfigurationCodeGenerator : ProviderCodeGenerator
    {
        private readonly IProviderConfigurationCodeGenerator _inner;
        private readonly Barrier _providerCodeBoundary;

        public SynchronizingProviderConfigurationCodeGenerator(
            IProviderConfigurationCodeGenerator inner,
            ProviderCodeGeneratorDependencies dependencies,
            Barrier providerCodeBoundary
        ) : base(dependencies)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _providerCodeBoundary = providerCodeBoundary
                ?? throw new ArgumentNullException(nameof(providerCodeBoundary));
        }

        public override MethodCallCodeFragment GenerateUseProvider(
            string connectionString,
            MethodCallCodeFragment? providerOptions
        )
        {
            WaitAt(_providerCodeBoundary, "provider-code");

            return _inner.GenerateUseProvider(connectionString, providerOptions);
        }
    }
}
