namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlTypeMappingSource
{
    private static readonly RelationalTypeMapping s_intMapping = new IntTypeMapping("int", DbType.Int32);

    private static readonly RelationalTypeMapping s_longMapping = new LongTypeMapping("bigint", DbType.Int64);

    private static readonly RelationalTypeMapping s_shortMapping = new ShortTypeMapping("smallint", DbType.Int16);

    private static readonly RelationalTypeMapping s_sbyteMapping = new SByteTypeMapping("tinyint", DbType.SByte);

    private static readonly RelationalTypeMapping s_byteMapping = new ByteTypeMapping("tinyint unsigned", DbType.Byte);

    private static readonly RelationalTypeMapping s_ushortMapping = new UShortTypeMapping(
        "smallint unsigned",
        DbType.UInt16);

    private static readonly RelationalTypeMapping s_uintMapping = new UIntTypeMapping("int unsigned", DbType.UInt32);

    private static readonly RelationalTypeMapping s_ulongMapping = new ULongTypeMapping(
        "bigint unsigned",
        DbType.UInt64);

    private static readonly RelationalTypeMapping s_boolMapping = new BoolTypeMapping("tinyint(1)", DbType.Boolean);

    private static readonly RelationalTypeMapping s_doubleMapping = MySqlDoubleTypeMapping.Default;

    private static readonly RelationalTypeMapping s_floatMapping = MySqlFloatTypeMapping.Default;

    private static readonly RelationalTypeMapping s_decimalMapping = new DecimalTypeMapping(
        $"decimal({DefaultDecimalPrecision},{DefaultDecimalScale})",
        DbType.Decimal,
        DefaultDecimalPrecision,
        DefaultDecimalScale);

    private static readonly RelationalTypeMapping s_dateTimeMapping =
        new MySqlDateTimeTypeMapping("datetime(6)");

    private static readonly RelationalTypeMapping s_timestampMapping =
        new MySqlDateTimeTypeMapping("timestamp(6)");

    private static readonly RelationalTypeMapping s_rowVersionMapping =
        new MySqlRowVersionTypeMapping();

    private static readonly RelationalTypeMapping s_dateOnlyMapping = new DateOnlyTypeMapping("date", DbType.Date);

    private static readonly MySqlTimeOnlyTypeMapping s_timeOnlyMapping = MySqlTimeOnlyTypeMapping.Default;

    private static readonly MySqlTimeSpanTypeMapping s_timeSpanMapping = MySqlTimeSpanTypeMapping.Default;

    private static readonly RelationalTypeMapping s_charClrMapping = MySqlCharTypeMapping.Default;

    private static readonly RelationalTypeMapping s_guidBinaryMapping = new MySqlGuidBinaryTypeMapping();

    // GUID text representations are ASCII-only (32 hex digits plus four hyphens), so
    // the column does not need utf8mb4 storage; Unicode: false keeps the on-disk and
    // wire footprint at one byte per character.
    private static readonly RelationalTypeMapping s_guidChar36Mapping = MySqlGuidStringTypeMapping.Default;

    private static readonly RelationalTypeMapping s_uuidMapping = MySqlGuidStringTypeMapping.Uuid;

    private static readonly RelationalTypeMapping s_uuidGuidMapping =
        (RelationalTypeMapping)s_uuidMapping.WithComposedConverter(new GuidToStringConverter());

    private static readonly RelationalTypeMapping s_guidVarchar36Mapping =
        new MySqlGuidStringTypeMapping("varchar(36)", DbType.String, 36, useKeyComparison: false);

    private static readonly RelationalTypeMapping s_jsonStringMapping = new MySqlJsonStringTypeMapping("json");

    // The relational model builder asks for FindMapping(typeof(JsonTypePlaceholder), null)
    // when it constructs the JSON container column for ToJson()-mapped owned entities;
    // returning null trips Microsoft.EntityFrameworkCore.Internal.RelationalStrings
    // UnsupportedJsonColumnType ("JSON columns require a provider-specific JSON store
    // type"). MySQL's native JSON column type satisfies the contract.
    // CLR type is MemoryStream (not string) so EF Core's GenerateJsonReader path can hand
    // the JSON column straight to a Utf8JsonReaderManager without a string -> MemoryStream
    // coercion that the base RelationalShapedQueryCompilingExpressionVisitor cannot
    // generate. See MySqlJsonContainerTypeMapping for the GetString -> MemoryStream
    // wrapping that keeps MySqlConnector's default json-as-string read path intact.
    private static readonly RelationalTypeMapping s_jsonContainerColumnMapping =
        new MySqlJsonContainerTypeMapping("json");

    private static readonly RelationalTypeMapping
        s_jsonElementMapping = MySqlJsonTypeMapping.CreateJsonElementMapping();

    private static readonly RelationalTypeMapping s_jsonDocumentMapping =
        MySqlJsonTypeMapping.CreateJsonDocumentMapping();

    private static readonly RelationalTypeMapping s_jsonNodeMapping = MySqlJsonTypeMapping.CreateJsonNodeMapping();

    private static readonly RelationalTypeMapping s_jsonObjectMapping = MySqlJsonTypeMapping.CreateJsonObjectMapping();

    private static readonly RelationalTypeMapping s_jsonArrayMapping = MySqlJsonTypeMapping.CreateJsonArrayMapping();

    private static readonly RelationalTypeMapping s_serverVersionMapping = new MySqlServerVersionTypeMapping();

    private static readonly RelationalTypeMapping s_stringMapping = new MySqlStringTypeMapping(
        "longtext",
        DbType.String,
        unicode: true);

    private static readonly RelationalTypeMapping s_byteArrayMapping =
        new ByteArrayTypeMapping("longblob", DbType.Binary);

    private static readonly RelationalTypeMapping s_mediumIntMapping = new IntTypeMapping("mediumint", DbType.Int32);

    private static readonly RelationalTypeMapping s_mediumIntUnsignedMapping =
        new UIntTypeMapping("mediumint unsigned", DbType.UInt32);

    private static readonly RelationalTypeMapping s_mediumTextMapping =
        new MySqlStringTypeMapping("mediumtext", DbType.String, unicode: true);

    private static readonly RelationalTypeMapping s_tinyTextMapping = new MySqlStringTypeMapping(
        "tinytext",
        DbType.String,
        unicode: true);

    private static readonly RelationalTypeMapping s_textMapping = new MySqlStringTypeMapping(
        "text",
        DbType.String,
        unicode: true);

    private static readonly RelationalTypeMapping s_mediumBlobMapping =
        new ByteArrayTypeMapping("mediumblob", DbType.Binary);

    private static readonly RelationalTypeMapping s_tinyBlobMapping =
        new ByteArrayTypeMapping("tinyblob", DbType.Binary);

    private static readonly RelationalTypeMapping s_blobMapping = new ByteArrayTypeMapping("blob", DbType.Binary);

    private static readonly RelationalTypeMapping s_varBinaryMapping =
        new ByteArrayTypeMapping("varbinary", DbType.Binary);

    private static readonly RelationalTypeMapping s_charMapping = new MySqlStringTypeMapping(
        "char",
        DbType.StringFixedLength,
        unicode: true);

    private static readonly RelationalTypeMapping s_varCharMapping = new MySqlStringTypeMapping(
        "varchar",
        DbType.String,
        unicode: true);

    private static readonly RelationalTypeMapping s_bitMapping = new BoolTypeMapping("bit(1)", DbType.Boolean);

    private static readonly RelationalTypeMapping s_yearMapping = new ShortTypeMapping("year", DbType.Int16);

    // Geometry round-trips as MySQL well-known-binary (WKB). The richer
    // NetTopologySuite-backed mapping ships in the optional spatial package; the
    // bare byte-array mapping here lets reverse engineering scaffold geometry
    // columns without forcing the spatial dependency.
    private static readonly RelationalTypeMapping s_geometryMapping =
        new ByteArrayTypeMapping("geometry", DbType.Binary);

    private static readonly Dictionary<Type, RelationalTypeMapping> s_clrMappings = new()
    {
        [typeof(int)] = s_intMapping,
        [typeof(long)] = s_longMapping,
        [typeof(short)] = s_shortMapping,
        [typeof(sbyte)] = s_sbyteMapping,
        [typeof(byte)] = s_byteMapping,
        [typeof(ushort)] = s_ushortMapping,
        [typeof(uint)] = s_uintMapping,
        [typeof(ulong)] = s_ulongMapping,
        [typeof(bool)] = s_boolMapping,
        [typeof(double)] = s_doubleMapping,
        [typeof(float)] = s_floatMapping,
        [typeof(decimal)] = s_decimalMapping,
        [typeof(DateTime)] = s_dateTimeMapping,
        [typeof(DateOnly)] = s_dateOnlyMapping,
        [typeof(TimeOnly)] = s_timeOnlyMapping,
        [typeof(TimeSpan)] = s_timeSpanMapping,
        [typeof(char)] = s_charClrMapping,
        [typeof(Guid)] = s_guidBinaryMapping,
        [typeof(string)] = s_stringMapping,
        [typeof(byte[])] = s_byteArrayMapping,
        [typeof(JsonElement)] = s_jsonElementMapping,
        [typeof(JsonDocument)] = s_jsonDocumentMapping,
        [typeof(JsonNode)] = s_jsonNodeMapping,
        [typeof(JsonObject)] = s_jsonObjectMapping,
        [typeof(JsonArray)] = s_jsonArrayMapping,
    };

    // FrozenDictionary trades a higher one-time construction cost for the fastest
    // possible TryGetValue path; the store-type lookup runs on every cold-path
    // FindMapping that resolves an unannotated property, so the read-throughput
    // matters here more than the construction cost.
    private static readonly FrozenDictionary<string, RelationalTypeMapping> s_storeTypeMappings =
        new Dictionary<string, RelationalTypeMapping>(StringComparer.OrdinalIgnoreCase)
        {
            ["int"] = s_intMapping,
            ["integer"] = s_intMapping,
            ["bigint"] = s_longMapping,
            ["smallint"] = s_shortMapping,
            ["smallint unsigned"] = s_ushortMapping,
            ["mediumint"] = s_mediumIntMapping,
            ["mediumint unsigned"] = s_mediumIntUnsignedMapping,
            ["tinyint"] = s_sbyteMapping,
            ["tinyint unsigned"] = s_byteMapping,
            ["int unsigned"] = s_uintMapping,
            ["bigint unsigned"] = s_ulongMapping,
            ["float"] = s_floatMapping,
            ["double"] = s_doubleMapping,
            ["decimal"] = s_decimalMapping,
            ["datetime"] = s_dateTimeMapping,
            ["timestamp"] = s_timestampMapping,
            ["date"] = s_dateOnlyMapping,
            ["time"] = s_timeOnlyMapping,
            ["year"] = s_yearMapping,
            ["bit"] = s_bitMapping,
            ["binary"] = s_guidBinaryMapping,
            ["guid"] = s_guidBinaryMapping,
            ["varbinary"] = s_varBinaryMapping,
            ["longblob"] = s_byteArrayMapping,
            ["mediumblob"] = s_mediumBlobMapping,
            ["tinyblob"] = s_tinyBlobMapping,
            ["blob"] = s_blobMapping,
            ["json"] = s_jsonStringMapping,
            ["char"] = s_charMapping,
            ["varchar"] = s_varCharMapping,
            ["longtext"] = s_stringMapping,
            ["mediumtext"] = s_mediumTextMapping,
            ["tinytext"] = s_tinyTextMapping,
            ["text"] = s_textMapping,
            ["geometry"] = s_geometryMapping,
        }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
}
