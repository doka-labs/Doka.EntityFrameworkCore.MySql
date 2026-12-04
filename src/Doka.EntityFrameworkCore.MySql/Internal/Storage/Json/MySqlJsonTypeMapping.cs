namespace Doka.EntityFrameworkCore.MySql;

internal static class MySqlJsonTypeMapping
{
    internal static readonly MethodInfo JsonElementParseMethod = typeof(JsonElement).GetRuntimeMethod(
        nameof(JsonElement.Parse),
        [typeof(string), typeof(JsonDocumentOptions)])!;

    internal static readonly MethodInfo JsonDocumentParseMethod = typeof(JsonDocument).GetRuntimeMethod(
        nameof(JsonDocument.Parse),
        [typeof(string), typeof(JsonDocumentOptions)])!;

    internal static readonly MethodInfo JsonNodeParseMethod = typeof(JsonNode).GetRuntimeMethod(
        nameof(JsonNode.Parse),
        [typeof(string), typeof(JsonNodeOptions?), typeof(JsonDocumentOptions)])!;

    /// <summary>
    /// Creates a JSON type mapping for <see cref="JsonElement" />.
    /// </summary>
    public static MySqlJsonTypeMapping<JsonElement> CreateJsonElementMapping() => new(
        new ValueConverter<JsonElement, string>(
            v => v.GetRawText(),
            v => JsonElement.Parse(v)),
        MySqlJsonValueComparers.JsonElementComparer);

    /// <summary>
    /// Creates a JSON type mapping for <see cref="JsonDocument" />.
    /// </summary>
    public static MySqlJsonTypeMapping<JsonDocument> CreateJsonDocumentMapping() => new(
        new ValueConverter<JsonDocument?, string>(
            v => v != null
                ? v.RootElement.GetRawText()
                : "null",
            v => JsonDocument.Parse(v, default)),
        MySqlJsonValueComparers.JsonDocumentComparer);

    /// <summary>
    /// Creates a JSON type mapping for <see cref="JsonNode" />.
    /// </summary>
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2026",
        Justification = "JsonNode.Parse and ToJsonString use well-known JSON types.")]
    [UnconditionalSuppressMessage(
        "AOT",
        "IL3050",
        Justification =
            "JsonNode.Parse / ToJsonString do not trigger runtime code generation for the JSON primitives this mapping handles.")]
    public static MySqlJsonTypeMapping<JsonNode> CreateJsonNodeMapping() => new(
        new ValueConverter<JsonNode?, string>(
            v => v != null
                ? v.ToJsonString()
                : "null",
            v => JsonNode.Parse(v, null)),
        MySqlJsonValueComparers.JsonNodeComparer);

    /// <summary>
    /// Creates a JSON type mapping for <see cref="JsonObject" />.
    /// </summary>
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2026",
        Justification = "JsonNode.Parse and ToJsonString use well-known JSON types.")]
    [UnconditionalSuppressMessage(
        "AOT",
        "IL3050",
        Justification =
            "JsonNode.Parse / ToJsonString do not trigger runtime code generation for the JSON primitives this mapping handles.")]
    public static MySqlJsonTypeMapping<JsonObject> CreateJsonObjectMapping() => new(
        new ValueConverter<JsonObject?, string>(
            v => v != null
                ? v.ToJsonString()
                : "null",
            v => (JsonObject?)JsonNode.Parse(v, null)),
        MySqlJsonValueComparers.JsonNodeComparer);

    /// <summary>
    /// Creates a JSON type mapping for <see cref="JsonArray" />.
    /// </summary>
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2026",
        Justification = "JsonNode.Parse and ToJsonString use well-known JSON types.")]
    [UnconditionalSuppressMessage(
        "AOT",
        "IL3050",
        Justification =
            "JsonNode.Parse / ToJsonString do not trigger runtime code generation for the JSON primitives this mapping handles.")]
    public static MySqlJsonTypeMapping<JsonArray> CreateJsonArrayMapping() => new(
        new ValueConverter<JsonArray?, string>(
            v => v != null
                ? v.ToJsonString()
                : "null",
            v => (JsonArray?)JsonNode.Parse(v, null)),
        MySqlJsonValueComparers.JsonNodeComparer);
}
