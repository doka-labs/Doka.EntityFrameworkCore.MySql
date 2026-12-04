namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

public sealed partial class MySqlProviderConnectionContractTests
{
    /// <summary>Verifies tracked materialization preserves binary and Char36 GUID mappings together.</summary>
    /// <param name="bootstrap">The configured connection ownership path.</param>
    [Theory]
    [InlineData("connection-string")]
    [InlineData("db-connection")]
    [InlineData("data-source")]
    public async Task Binary16_transport_materializes_tracked_guid_mappings(
        string bootstrap
    )
    {
        // Arrange
        await using var lease = CreateOptionsLease<GuidContext>(bootstrap, requireUserVariables: false);
        await using var context = new GuidContext(lease.Options);

        await ResetGuidTablesAsync(context, cancellationToken: CancellationToken.None);

        try
        {
            var expected = await SeedGuidItemAsync(context, cancellationToken: CancellationToken.None);

            // Act
            var tracked = await context
                .Items
                .Include(item => item.Children)
                .SingleAsync(item => item.Id == expected.Id, CancellationToken.None);

            // Assert
            Assert.Equal(expected.AlternateId, tracked.AlternateId);
            Assert.Equal(expected.BinaryValue, tracked.BinaryValue);
            Assert.Null(tracked.OptionalBinaryValue);
            Assert.Equal(expected.TextValue, tracked.TextValue);
            Assert.Null(tracked.OptionalTextValue);
            Assert.Equal(
                expected.Children.Single()
                    .ExternalId,
                Assert.Single(tracked.Children)
                    .ExternalId);
        }
        finally
        {
            await DropGuidTablesAsync(context, cancellationToken: CancellationToken.None);
        }
    }

    /// <summary>Verifies a no-tracking alternate-key query preserves the GUID primary key.</summary>
    /// <param name="bootstrap">The configured connection ownership path.</param>
    [Theory]
    [InlineData("connection-string")]
    [InlineData("db-connection")]
    [InlineData("data-source")]
    public async Task Binary16_transport_materializes_no_tracking_guid_query(
        string bootstrap
    )
    {
        // Arrange
        await using var lease = CreateOptionsLease<GuidContext>(bootstrap, requireUserVariables: false);
        await using var context = new GuidContext(lease.Options);

        await ResetGuidTablesAsync(context, cancellationToken: CancellationToken.None);

        try
        {
            var expected = await SeedGuidItemAsync(context, cancellationToken: CancellationToken.None);

            // Act
            var loaded = await context
                .Items
                .AsNoTracking()
                .SingleAsync(item => item.AlternateId == expected.AlternateId, CancellationToken.None);

            // Assert
            Assert.Equal(expected.Id, loaded.Id);
        }
        finally
        {
            await DropGuidTablesAsync(context, cancellationToken: CancellationToken.None);
        }
    }

    /// <summary>Verifies Find translates a GUID key through the configured binary transport.</summary>
    /// <param name="bootstrap">The configured connection ownership path.</param>
    [Theory]
    [InlineData("connection-string")]
    [InlineData("db-connection")]
    [InlineData("data-source")]
    public async Task Binary16_transport_finds_guid_primary_key(
        string bootstrap
    )
    {
        // Arrange
        await using var lease = CreateOptionsLease<GuidContext>(bootstrap, requireUserVariables: false);
        await using var context = new GuidContext(lease.Options);

        await ResetGuidTablesAsync(context, cancellationToken: CancellationToken.None);

        try
        {
            var expected = await SeedGuidItemAsync(context, cancellationToken: CancellationToken.None);

            // Act
            var found = await context.Items.FindAsync([expected.Id], CancellationToken.None);

            // Assert
            Assert.NotNull(found);
            Assert.Equal(expected.Id, found.Id);
        }
        finally
        {
            await DropGuidTablesAsync(context, cancellationToken: CancellationToken.None);
        }
    }

    /// <summary>Verifies compiled GUID queries retain their included relationship.</summary>
    /// <param name="bootstrap">The configured connection ownership path.</param>
    [Theory]
    [InlineData("connection-string")]
    [InlineData("db-connection")]
    [InlineData("data-source")]
    public async Task Binary16_transport_materializes_compiled_guid_query(
        string bootstrap
    )
    {
        // Arrange
        await using var lease = CreateOptionsLease<GuidContext>(bootstrap, requireUserVariables: false);
        await using var context = new GuidContext(lease.Options);

        await ResetGuidTablesAsync(context, cancellationToken: CancellationToken.None);

        try
        {
            var expected = await SeedGuidItemAsync(context, cancellationToken: CancellationToken.None);
            var query = CreateCompiledGuidQuery();

            // Act
            var compiled = await query(context, expected.Id)
                .SingleAsync(CancellationToken.None);

            // Assert
            Assert.Equal(expected.Id, compiled.Id);
            Assert.Single(compiled.Children);
        }
        finally
        {
            await DropGuidTablesAsync(context, cancellationToken: CancellationToken.None);
        }
    }

    /// <summary>Verifies updates preserve both nullable binary and Char36 GUID values.</summary>
    /// <param name="bootstrap">The configured connection ownership path.</param>
    [Theory]
    [InlineData("connection-string")]
    [InlineData("db-connection")]
    [InlineData("data-source")]
    public async Task Binary16_transport_updates_optional_guid_values(
        string bootstrap
    )
    {
        // Arrange
        await using var lease = CreateOptionsLease<GuidContext>(bootstrap, requireUserVariables: false);
        await using var context = new GuidContext(lease.Options);

        await ResetGuidTablesAsync(context, cancellationToken: CancellationToken.None);

        try
        {
            var expected = await SeedGuidItemAsync(context, cancellationToken: CancellationToken.None);
            var query = CreateCompiledGuidQuery();
            var compiled = await query(context, expected.Id)
                .SingleAsync(CancellationToken.None);

            var optionalBinary = expected.Children.Single()
                .ExternalId;

            compiled.OptionalBinaryValue = optionalBinary;
            compiled.OptionalTextValue = expected.TextValue;

            // Act
            var saved = await context.SaveChangesAsync(CancellationToken.None);

            context.ChangeTracker.Clear();

            var loaded = await context.Items.SingleAsync(item => item.Id == expected.Id, CancellationToken.None);

            // Assert
            Assert.Equal(1, saved);
            Assert.Equal(optionalBinary, loaded.OptionalBinaryValue);
            Assert.Equal(expected.TextValue, loaded.OptionalTextValue);
        }
        finally
        {
            await DropGuidTablesAsync(context, cancellationToken: CancellationToken.None);
        }
    }

    /// <summary>Verifies raw binary and character storage independently of EF materialization.</summary>
    /// <param name="bootstrap">The configured connection ownership path.</param>
    [Theory]
    [InlineData("connection-string")]
    [InlineData("db-connection")]
    [InlineData("data-source")]
    public async Task Binary16_transport_persists_binary_and_char36_storage(
        string bootstrap
    )
    {
        // Arrange
        await using var lease = CreateOptionsLease<GuidContext>(bootstrap, requireUserVariables: false);
        await using var context = new GuidContext(lease.Options);

        await ResetGuidTablesAsync(context, cancellationToken: CancellationToken.None);

        try
        {
            var expected = await SeedGuidItemAsync(context, cancellationToken: CancellationToken.None);
            var connection = context.Database.GetDbConnection();

            await context.Database.OpenConnectionAsync(CancellationToken.None);

            // Act
            var binaryHex = Convert.ToString(
                await ExecuteScalarAsync(
                    connection,
                    $"SELECT HEX(`Id`) FROM `{GuidItemTable}`;",
                    CancellationToken.None),
                CultureInfo.InvariantCulture);

            var text = Convert.ToString(
                await ExecuteScalarAsync(
                    connection,
                    $"SELECT CAST(`TextValue` AS CHAR(36)) FROM `{GuidItemTable}`;",
                    CancellationToken.None),
                CultureInfo.InvariantCulture);

            // Assert
            Assert.Equal("00112233445566778899AABBCCDDEEFF", binaryHex);
            Assert.Equal(expected.TextValue.ToString("D", CultureInfo.InvariantCulture), text);
        }
        finally
        {
            await context.Database.CloseConnectionAsync();
            await DropGuidTablesAsync(context, cancellationToken: CancellationToken.None);
        }
    }

    /// <summary>
    /// Seeds the complete GUID transport graph before observing its query behavior.
    /// </summary>
    /// <param name="cancellationToken">The token to observe while performing this operation.</param>
    /// <param name="context">The context used by this scenario.</param>
    private static async Task<GuidItem> SeedGuidItemAsync(
        GuidContext context,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var item = new GuidItem
        {
            Id = Guid.Parse("00112233-4455-6677-8899-aabbccddeeff"),
            AlternateId = Guid.Parse("10213243-5465-7687-98a9-bacbdcedfe0f"),
            BinaryValue = Guid.Parse("20314253-6475-8697-a8b9-cadbecfd0e1f"),
            OptionalBinaryValue = null,
            TextValue = Guid.Parse("30415263-7485-96a7-b8c9-daebfc0d1e2f"),
            OptionalTextValue = null,
            Children =
            {
                new GuidChild
                {
                    Sequence = 1,
                    ExternalId = Guid.Parse("40516273-8495-a6b7-c8d9-eafb0c1d2e3f"),
                },
            },
        };

        context.Items.Add(item);

        // WHY: Every transport case requires the same complete parent/child
        // graph; qualify the seed before observing a particular query path.
        Assert.Equal(2, await context.SaveChangesAsync(cancellationToken));
        context.ChangeTracker.Clear();

        return item;
    }

    private static Func<GuidContext, Guid, IAsyncEnumerable<GuidItem>> CreateCompiledGuidQuery()
        => EF.CompileAsyncQuery((GuidContext queryContext, Guid queryId) => queryContext
            .Items
            .Include(item => item.Children)
            .Where(item => item.Id == queryId));

    /// <summary>
    /// Recreates the GUID parent and child tables before a transport scenario.
    /// </summary>
    /// <param name="cancellationToken">The token to observe while performing this operation.</param>
    /// <param name="context">The context used by this scenario.</param>
    private static async Task ResetGuidTablesAsync(
        DbContext context,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        await DropGuidTablesAsync(context, cancellationToken: cancellationToken);

        await context.Database.ExecuteSqlRawAsync(
            $"CREATE TABLE `{GuidItemTable}` ("
            + "`Id` binary(16) NOT NULL, "
            + "`AlternateId` binary(16) NOT NULL, "
            + "`BinaryValue` binary(16) NOT NULL, "
            + "`OptionalBinaryValue` binary(16) NULL, "
            + "`TextValue` char(36) NOT NULL, "
            + "`OptionalTextValue` char(36) NULL, "
            + "PRIMARY KEY (`Id`), "
            + "UNIQUE KEY `AK_ProviderContractGuidItems_AlternateId` (`AlternateId`));",
            cancellationToken);

        await context.Database.ExecuteSqlRawAsync(
            $"CREATE TABLE `{GuidChildTable}` ("
            + "`OwnerId` binary(16) NOT NULL, "
            + "`Sequence` int NOT NULL, "
            + "`ExternalId` binary(16) NULL, "
            + "PRIMARY KEY (`OwnerId`, `Sequence`), "
            + "CONSTRAINT `FK_ProviderContractGuidChildren_Items` FOREIGN KEY (`OwnerId`) "
            + $"REFERENCES `{GuidItemTable}` (`Id`) ON DELETE CASCADE);",
            cancellationToken);
    }

    /// <summary>
    /// Removes the GUID transport tables during setup or explicit cleanup.
    /// </summary>
    /// <remarks>
    /// Setup observes its caller token; finally blocks pass <see cref="CancellationToken.None" />
    /// so cleanup can finish after cancellation.
    /// </remarks>
    /// <param name="cancellationToken">The token to observe while performing this operation.</param>
    /// <param name="context">The context used by this scenario.</param>
    private static async Task DropGuidTablesAsync(
        DbContext context,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        await context.Database.ExecuteSqlRawAsync(
            $"DROP TABLE IF EXISTS `{GuidChildTable}`;",
            cancellationToken);

        await context.Database.ExecuteSqlRawAsync(
            $"DROP TABLE IF EXISTS `{GuidItemTable}`;",
            cancellationToken);
    }

    private sealed class GuidContext : DbContext
    {
        public GuidContext(
            DbContextOptions<GuidContext> options
        ) : base(options) { }

        public DbSet<GuidItem> Items => Set<GuidItem>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            var item = modelBuilder.Entity<GuidItem>();
            item.ToTable(GuidItemTable);
            item.HasKey(entity => entity.Id);
            item.HasAlternateKey(entity => entity.AlternateId);
            item
                .Property(entity => entity.TextValue)
                .HasMySqlGuidFormat(MySqlGuidFormat.Char36);

            item
                .Property(entity => entity.OptionalTextValue)
                .HasMySqlGuidFormat(MySqlGuidFormat.Char36);

            var child = modelBuilder.Entity<GuidChild>();
            child.ToTable(GuidChildTable);
            child.HasKey(entity => new
            {
                entity.OwnerId,
                entity.Sequence,
            });

            child
                .HasOne(entity => entity.Owner)
                .WithMany(entity => entity.Children)
                .HasForeignKey(entity => entity.OwnerId);
        }
    }

    private sealed class GuidItem
    {
        public Guid Id { get; init; }

        public Guid AlternateId { get; init; }

        public Guid BinaryValue { get; init; }

        public Guid? OptionalBinaryValue { get; set; }

        public Guid TextValue { get; init; }

        public Guid? OptionalTextValue { get; set; }

        public ICollection<GuidChild> Children { get; } = [];
    }

    private sealed class GuidChild
    {
        public Guid OwnerId { get; init; }

        public int Sequence { get; init; }

        public Guid? ExternalId { get; init; }

        public GuidItem Owner { get; init; } = null!;
    }
}
