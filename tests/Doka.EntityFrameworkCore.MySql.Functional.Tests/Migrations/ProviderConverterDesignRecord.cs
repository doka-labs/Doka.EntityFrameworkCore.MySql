using System.Text.Json.Nodes;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Entity used by the provider-owned converter design model.
/// </summary>
public sealed class ProviderConverterDesignRecord
{
    /// <summary>
    /// Gets or sets the key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the JSON element.
    /// </summary>
    public JsonElement Element { get; set; }

    /// <summary>
    /// Gets or sets the JSON document.
    /// </summary>
    public JsonDocument? Document { get; set; }

    /// <summary>
    /// Gets or sets the JSON node.
    /// </summary>
    public JsonNode? Node { get; set; }

    /// <summary>
    /// Gets or sets the JSON object.
    /// </summary>
    public JsonObject? ObjectValue { get; set; }

    /// <summary>
    /// Gets or sets the JSON array.
    /// </summary>
    public JsonArray? Array { get; set; }

    /// <summary>
    /// Gets or sets the row version.
    /// </summary>
    public byte[] Version { get; set; } = [];
}
