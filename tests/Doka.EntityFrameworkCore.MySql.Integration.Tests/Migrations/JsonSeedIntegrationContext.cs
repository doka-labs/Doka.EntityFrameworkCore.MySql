using System.Text.Json.Nodes;

namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

internal sealed class JsonSeedIntegrationContext : DbContext
{
    /// <summary>
    /// Initializes the JsonSeedIntegrationContext fixture.
    /// </summary>
    public JsonSeedIntegrationContext(
        DbContextOptions<JsonSeedIntegrationContext> options
    ) : base(options) { }

    /// <inheritdoc />
    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        modelBuilder.Entity<JsonSeedIntegrationRecord>(entity =>
        {
            entity.ToTable(JsonSeedIntegrationContract.Table);
            entity.HasKey(record => record.Id);
            entity
                .Property(record => record.Document)
                .IsRequired();

            entity
                .Property(record => record.Node)
                .IsRequired();

            entity
                .Property(record => record.ObjectValue)
                .IsRequired();

            entity
                .Property(record => record.Array)
                .IsRequired();

            entity.HasData(
                new JsonSeedIntegrationRecord
                {
                    Id = 1,
                    Element = JsonElement.Parse(JsonSeedIntegrationContract.ElementJson),
                    Document = JsonDocument.Parse(JsonSeedIntegrationContract.DocumentJson),
                    Node = JsonNode.Parse(JsonSeedIntegrationContract.NodeJson)!,
                    ObjectValue = (JsonObject)JsonNode.Parse(JsonSeedIntegrationContract.ObjectJson)!,
                    Array = (JsonArray)JsonNode.Parse(JsonSeedIntegrationContract.ArrayJson)!,
                });
        });
    }
}
