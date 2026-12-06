namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class TemporalTableIntegrationTests
{
    private static Task VerifyDatabaseModelAsync(
        TemporalSchema schema,
        CancellationToken cancellationToken
    )
    {
        // WHY: The scaffolding services are synchronous; the token only guards entry.
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var serviceProvider = ScaffoldingTestServices.CreateDesignTimeServiceProvider();
        using var scope = serviceProvider.CreateScope();
        var factory = scope.ServiceProvider.GetRequiredService<IDatabaseModelFactory>();

        // Act
        var databaseModel = factory.Create(schema.Connection.ConnectionString, CreateScaffoldingOptions());

        // Assert
        var sourceTable = Assert.Single(databaseModel.Tables);

        Assert.Equal(TableName, sourceTable.Name);
        Assert.True(
            sourceTable.FindAnnotation(MySqlAnnotationNames.TemporalSourceIsTemporal)
                ?.Value as bool?);

        Assert.Equal(
            PeriodStartColumnName,
            sourceTable.FindAnnotation(MySqlAnnotationNames.TemporalSourcePeriodStartColumn)
                ?.Value);

        Assert.Equal(
            PeriodEndColumnName,
            sourceTable.FindAnnotation(MySqlAnnotationNames.TemporalSourcePeriodEndColumn)
                ?.Value);

        if (IsMySql(schema.Target))
        {
            Assert.Equal(
                HistoryTableName,
                sourceTable.FindAnnotation(MySqlAnnotationNames.TemporalSourceHistoryTable)
                    ?.Value);

            Assert.Equal(
                TestDatabaseName,
                sourceTable.FindAnnotation(MySqlAnnotationNames.TemporalSourceHistorySchema)
                    ?.Value);
        }
        else
        {
            Assert.Null(sourceTable.FindAnnotation(MySqlAnnotationNames.TemporalSourceHistoryTable));
            Assert.Null(sourceTable.FindAnnotation(MySqlAnnotationNames.TemporalSourceHistorySchema));
        }

        return Task.CompletedTask;
    }

    private static Task VerifyScaffoldedContextAsync(
        TemporalSchema schema,
        CancellationToken cancellationToken
    )
    {
        // WHY: The scaffolding services are synchronous; the token only guards entry.
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var connectionString = schema.Connection.ConnectionString;
        using var serviceProvider = ScaffoldingTestServices.CreateDesignTimeServiceProvider();
        using var scope = serviceProvider.CreateScope();
        var scaffolder = scope.ServiceProvider.GetRequiredService<IReverseEngineerScaffolder>();

        // Act
        var scaffoldedModel = scaffolder.ScaffoldModel(
            connectionString,
            CreateScaffoldingOptions(),
            new ModelReverseEngineerOptions(),
            ScaffoldingTestServices.CreateCodeGenerationOptions(
                connectionString,
                contextName: "TemporalSchemaContext"));

        var contextCode = scaffoldedModel.ContextFile.Code;

        // Assert
        Assert.Contains("tableBuilder.IsTemporal(temporalTableBuilder =>", contextCode);
        Assert.Contains($".HasPeriodStart(\"{PeriodStartColumnName}\")", contextCode);
        Assert.Contains($".HasPeriodEnd(\"{PeriodEndColumnName}\")", contextCode);
        Assert.Contains($".HasColumnName(\"{PeriodStartColumnName}\")", contextCode);
        Assert.Contains($".HasColumnName(\"{PeriodEndColumnName}\")", contextCode);

        if (IsMySql(schema.Target))
        {
            Assert.Contains(
                $"temporalTableBuilder.UseHistoryTable(\"{HistoryTableName}\", " + $"\"{TestDatabaseName}\")",
                contextCode);
        }
        else
        {
            Assert.DoesNotContain("temporalTableBuilder.UseHistoryTable(", contextCode);
        }

        return Task.CompletedTask;
    }

    private static DatabaseModelFactoryOptions CreateScaffoldingOptions() => new(
        [
            TableName,
            HistoryTableName,
        ],
        Array.Empty<string>());
}
