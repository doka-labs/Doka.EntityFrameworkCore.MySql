namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

internal static class JsonSeedIntegrationContract
{
    /// <summary>
    /// The table used by this migration fixture.
    /// </summary>
    public const string Table = "DokaJsonSeedRecords";

    /// <summary>
    /// The element JSON used by this migration fixture.
    /// </summary>
    public const string ElementJson = """{"kind":"element","value":"it's here"}""";

    /// <summary>
    /// The document JSON used by this migration fixture.
    /// </summary>
    public const string DocumentJson = """{"kind":"document","value":"C:\\data"}""";

    /// <summary>
    /// The node JSON used by this migration fixture.
    /// </summary>
    public const string NodeJson = """{"kind":"node","value":"quoted \"value\""}""";

    /// <summary>
    /// The object JSON used by this migration fixture.
    /// </summary>
    public const string ObjectJson = "{\"kind\":\"object\",\"value\":\"gr\u00FCn\"}";

    /// <summary>
    /// The array JSON used by this migration fixture.
    /// </summary>
    public const string ArrayJson = """["array","line\nbreak","it's here"]""";
}
