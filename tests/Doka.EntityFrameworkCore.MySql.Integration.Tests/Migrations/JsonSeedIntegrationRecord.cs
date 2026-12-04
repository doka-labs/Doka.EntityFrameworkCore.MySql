using System.Text.Json.Nodes;

namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

internal sealed class JsonSeedIntegrationRecord
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the element.
    /// </summary>
    public JsonElement Element { get; set; }

    /// <summary>
    /// Gets or sets the document.
    /// </summary>
    public JsonDocument Document { get; set; } = null!;

    /// <summary>
    /// Gets or sets the node.
    /// </summary>
    public JsonNode Node { get; set; } = null!;

    /// <summary>
    /// Gets or sets the object value.
    /// </summary>
    public JsonObject ObjectValue { get; set; } = null!;

    /// <summary>
    /// Gets or sets the array.
    /// </summary>
    public JsonArray Array { get; set; } = null!;
}
