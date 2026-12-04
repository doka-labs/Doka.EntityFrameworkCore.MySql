namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlTypeMappingSource : RelationalTypeMappingSource
{
    // utf8mb4 uses at most four bytes per character. A 255-character key part
    // therefore occupies at most 1,020 bytes and lets three conventional parts
    // fit below the 3,072-byte index limit of every supported engine.
    private const int DefaultKeyOrIndexLength = 255;

    // utf8mb4 may require four bytes per character. MySQL limits a VARCHAR
    // column to 65,535 bytes, so larger implicit strings must use a text type.
    private const int MaximumUtf8Mb4VarCharLength = 16383;

    private const int DefaultDateTimePrecision = 6;
    private const int DefaultTimePrecision = 6;

    // v1.0 default decimal precision/scale changed from the MySQL maximum (65,30) to
    // the practical real-world default (18,2). The previous default reserved the
    // maximum on-disk row footprint for every unattributed decimal column and would
    // silently widen existing schemata on the first post-upgrade migration. See
    // ADR D-006 for the breaking-change rationale, migration recipe, and the
    // ImplicitDecimalPrecisionDefaulted warning that fires on first use per context.
    private const int DefaultDecimalPrecision = 18;
    private const int DefaultDecimalScale = 2;

    private readonly MySqlSingletonOptions _mySqlSingletonOptions;

    public MySqlTypeMappingSource(
        TypeMappingSourceDependencies dependencies,
        RelationalTypeMappingSourceDependencies relationalDependencies,
        IEnumerable<ISingletonOptions> singletonOptions
    ) : base(dependencies, relationalDependencies)
    {
        ArgumentNullException.ThrowIfNull(singletonOptions);

        _mySqlSingletonOptions = singletonOptions
            .OfType<MySqlSingletonOptions>()
            .Single();
    }

    /// <inheritdoc />
    public override RelationalTypeMapping? FindMapping(
        IElementType elementType
    )
    {
        ArgumentNullException.ThrowIfNull(elementType);

        var storeType = (string?)elementType[RelationalAnnotationNames.StoreType];
        var converter = elementType.GetValueConverter();
        var providerClrType = (elementType.GetProviderClrType()
                ?? converter?.ProviderClrType
                ?? elementType.ClrType)
            .UnwrapNullableType();

        var precision = elementType.GetPrecision();

        if (string.IsNullOrWhiteSpace(storeType)
            && precision is < 0 or > 6
            && IsTemporalPrecisionType(providerClrType))
        {
            // Primitive-collection element facets describe JSON model metadata;
            // they do not declare a MySQL temporal column. Preserve the facet on
            // IElementType while using the provider's valid default mapping for
            // serialization. Explicit temporal store types remain fail-closed.
            var mappingInfo = new RelationalTypeMappingInfo(elementType) with { Precision = null };
            var mapping = FindMapping(mappingInfo)
                ?.WithComposedConverter(
                    converter,
                    jsonValueReaderWriter: mappingInfo.JsonValueReaderWriter);

            ValidateMapping(mapping, property: null);

            return (RelationalTypeMapping?)mapping;
        }

        return base.FindMapping(elementType);
    }

    protected override RelationalTypeMapping? FindMapping(
        in RelationalTypeMappingInfo mappingInfo
    )
    {
        var clrType = mappingInfo.ClrType?.UnwrapNullableType();

        if (mappingInfo.StoreTypeName is { } storeTypeName
            && storeTypeName
                .AsSpan()
                .Trim()
                .Equals("uuid", StringComparison.OrdinalIgnoreCase)
            && clrType is not null
            && clrType != typeof(Guid)
            && clrType != typeof(string))
        {
            // Returning null would let EF Core compose an unrelated numeric
            // converter and silently attach its mapping to a UUID column.
            throw new InvalidOperationException(
                $"MariaDB UUID columns require a Guid or string provider CLR type, not '{clrType.FullName}'.");
        }

        if (clrType == typeof(byte[])
            && mappingInfo.ElementTypeMapping is not null)
        {
            return base.FindMapping(mappingInfo);
        }

        if (TryFindClrTypeMapping(mappingInfo, clrType, out var clrSpecific))
        {
            return clrSpecific;
        }

        if (TryFindStoreTypeMapping(mappingInfo, clrType, out var storeSpecific))
        {
            return storeSpecific;
        }

        if (clrType is not null
            && s_clrMappings.TryGetValue(clrType, out var clrTypeMapping))
        {
            return AdjustMappingForFacets(clrTypeMapping, mappingInfo, null);
        }

        return base.FindMapping(mappingInfo);
    }

    /// <summary>Resolves CLR types whose mapping does not depend on a named store type; <see langword="false" /> leaves the lookup open.</summary>
    private bool TryFindClrTypeMapping(
        in RelationalTypeMappingInfo mappingInfo,
        Type? clrType,
        out RelationalTypeMapping? result
    )
    {
        if (clrType == typeof(MySqlServerVersion))
        {
            result = s_serverVersionMapping;
            return true;
        }

        if (clrType == typeof(Guid))
        {
            result = CreateGuidMapping(mappingInfo);
            return true;
        }

        if (clrType == typeof(char))
        {
            result = string.IsNullOrWhiteSpace(mappingInfo.StoreTypeName)
                ? s_charClrMapping
                : new MySqlCharTypeMapping(mappingInfo.StoreTypeName);

            return true;
        }

        if (clrType == typeof(JsonTypePlaceholder))
        {
            result = s_jsonContainerColumnMapping;
            return true;
        }

        if (clrType == typeof(byte[])
            && mappingInfo.IsRowVersion == true)
        {
            result = s_rowVersionMapping;
            return true;
        }

        if (clrType is not null)
        {
            if (clrType == typeof(decimal))
            {
                result = CreateDecimalMapping(mappingInfo);
                return true;
            }

            if (clrType == typeof(DateTime))
            {
                result = CreateDateTimeMapping(mappingInfo);
                return true;
            }

            if (clrType == typeof(DateOnly))
            {
                result = s_dateOnlyMapping;
                return true;
            }

            if (clrType == typeof(TimeOnly))
            {
                result = CreateTimeOnlyMapping(mappingInfo);
                return true;
            }

            if (clrType == typeof(TimeSpan))
            {
                result = CreateTimeSpanMapping(mappingInfo);
                return true;
            }
        }

        // JSON CLR types: prefer the CLR-type-specific mapping even when a store type is specified,
        // so that ValueConverter and ValueComparer are preserved.
        if (clrType is not null
            && (clrType == typeof(JsonElement)
                || clrType == typeof(JsonDocument)
                || clrType == typeof(JsonNode)
                || clrType == typeof(JsonObject)
                || clrType == typeof(JsonArray))
            && s_clrMappings.TryGetValue(clrType, out var jsonClrMapping))
        {
            result = jsonClrMapping;
            return true;
        }

        result = null;
        return false;
    }

    /// <summary>Resolves a named store type; a <see langword="null" /> result with <see langword="true" /> means the pairing has no mapping.</summary>
    private bool TryFindStoreTypeMapping(
        in RelationalTypeMappingInfo mappingInfo,
        Type? clrType,
        out RelationalTypeMapping? result
    )
    {
        if (!string.IsNullOrWhiteSpace(mappingInfo.StoreTypeName))
        {
            var normalizedStoreType = NormalizeStoreTypeName(mappingInfo.StoreTypeName);

            if (normalizedStoreType == "tinyint")
            {
                result = ResolveTinyIntMapping(mappingInfo);
                return true;
            }

            if (normalizedStoreType == "bit")
            {
                result = ResolveBitMapping(mappingInfo);
                return true;
            }

            if (normalizedStoreType == "uuid")
            {
                var mapping = GetUuidMapping();

                if (clrType is null
                    || clrType == typeof(Guid))
                {
                    result = s_uuidGuidMapping;
                    return true;
                }

                result = clrType == typeof(string)
                    ? mapping
                    : null;

                return true;
            }

            if (normalizedStoreType is "enum" or "set")
            {
                result = new MySqlStringTypeMapping(
                    mappingInfo.StoreTypeName,
                    DbType.String,
                    unicode: true);

                return true;
            }

            if (normalizedStoreType == "double"
                && mappingInfo.StoreTypeName.Contains("unsigned", StringComparison.OrdinalIgnoreCase))
            {
                result = new MySqlDoubleTypeMapping(mappingInfo.StoreTypeName);
                return true;
            }

            if (normalizedStoreType == "float"
                && mappingInfo.StoreTypeName.Contains("unsigned", StringComparison.OrdinalIgnoreCase))
            {
                result = new MySqlFloatTypeMapping(mappingInfo.StoreTypeName);
                return true;
            }

            if (clrType == typeof(byte[])
                && normalizedStoreType is "binary" or "varbinary" or "blob" or "longblob")
            {
                result = CreateByteArrayMapping(mappingInfo, normalizedStoreType);
                return true;
            }

            if (s_storeTypeMappings.TryGetValue(normalizedStoreType, out var storeTypeMapping)
                && (clrType is null || clrType == storeTypeMapping.ClrType))
            {
                result = AdjustMappingForFacets(storeTypeMapping, mappingInfo, normalizedStoreType);
                return true;
            }
        }

        result = null;
        return false;
    }

    private static bool IsTemporalPrecisionType(
        Type clrType
    ) => clrType == typeof(DateTime)
        || clrType == typeof(TimeOnly)
        || clrType == typeof(TimeSpan);

    private static RelationalTypeMapping ResolveTinyIntMapping(
        RelationalTypeMappingInfo mappingInfo
    )
    {
        var clrType = mappingInfo.ClrType?.UnwrapNullableType();

        if (clrType == typeof(bool)
            || IsBooleanTinyIntStoreType(mappingInfo.StoreTypeName))
        {
            return s_boolMapping;
        }

        return s_sbyteMapping;
    }

    private static RelationalTypeMapping ResolveBitMapping(
        RelationalTypeMappingInfo mappingInfo
    )
    {
        var storeType = mappingInfo.StoreTypeName;

        if (string.IsNullOrWhiteSpace(storeType)
            || storeType
                .Trim()
                .Equals("bit", StringComparison.OrdinalIgnoreCase)
            || storeType
                .Trim()
                .Equals("bit(1)", StringComparison.OrdinalIgnoreCase))
        {
            return s_bitMapping;
        }

        return new ULongTypeMapping(storeType, DbType.UInt64);
    }

    private string NormalizeStoreTypeName(
        string storeTypeName
    )
    {
        bool? unicode = null;
        int? size = null;
        int? precision = null;
        int? scale = null;

        var baseStoreType = ParseStoreTypeName(storeTypeName, ref unicode, ref size, ref precision, ref scale);

        return baseStoreType
            .Trim()
            .ToLowerInvariant();
    }

    private static bool IsBooleanTinyIntStoreType(
        string? storeTypeName
    )
    {
        if (string.IsNullOrWhiteSpace(storeTypeName))
        {
            return false;
        }

        var normalizedStoreType = storeTypeName
            .Trim()
            .ToLowerInvariant();

        return normalizedStoreType is "tinyint(1)" or "tinyint(1) unsigned";
    }

    private static RelationalTypeMapping AdjustMappingForFacets(
        RelationalTypeMapping mapping,
        RelationalTypeMappingInfo mappingInfo,
        string? normalizedStoreType
    )
    {
        var clrType = mappingInfo.ClrType?.UnwrapNullableType();

        if (normalizedStoreType is "char" or "varchar" or "text" or "longtext"
            || (clrType == typeof(string) && normalizedStoreType != "json"))
        {
            return CreateStringMapping(mappingInfo, normalizedStoreType);
        }

        if (clrType == typeof(byte[])
            || normalizedStoreType is "binary" or "varbinary" or "blob" or "longblob")
        {
            return CreateByteArrayMapping(mappingInfo, normalizedStoreType);
        }

        if (clrType == typeof(decimal)
            || normalizedStoreType == "decimal")
        {
            return CreateDecimalMapping(mappingInfo);
        }

        if (clrType == typeof(DateTime)
            || normalizedStoreType is "datetime" or "timestamp")
        {
            return CreateDateTimeMapping(mappingInfo, normalizedStoreType);
        }

        if (clrType == typeof(TimeOnly)
            || normalizedStoreType == "time")
        {
            return CreateTimeOnlyMapping(mappingInfo);
        }

        if (clrType == typeof(TimeSpan))
        {
            return CreateTimeSpanMapping(mappingInfo);
        }

        return mapping;
    }
}
