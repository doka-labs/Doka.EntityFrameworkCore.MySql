namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlTypeMappingSource
{
    private RelationalTypeMapping CreateGuidMapping(
        RelationalTypeMappingInfo mappingInfo
    )
    {
        var normalizedStoreType = !string.IsNullOrWhiteSpace(mappingInfo.StoreTypeName)
            ? NormalizeStoreTypeName(mappingInfo.StoreTypeName)
            : null;

        var size = mappingInfo.Size;

        var mapping = normalizedStoreType switch
        {
            "char" => size == 36
                ? s_guidChar36Mapping
                : new StringTypeMapping(
                    $"char({size.GetValueOrDefault(36)})",
                    DbType.StringFixedLength,
                    unicode: true,
                    size),
            "varchar" => size == 36
                ? s_guidVarchar36Mapping
                : new StringTypeMapping($"varchar({size.GetValueOrDefault(36)})", DbType.String, unicode: true, size),
            "binary" => size == 16
                ? s_guidBinaryMapping
                : new MySqlGuidBinaryTypeMapping($"binary({size.GetValueOrDefault(16)})"),
            "uuid" => GetUuidMapping(),
            _ => _mySqlSingletonOptions.DefaultGuidFormat switch
            {
                MySqlGuidFormat.Binary16 => s_guidBinaryMapping,
                MySqlGuidFormat.Char36 => s_guidChar36Mapping,
                MySqlGuidFormat.Uuid => GetUuidMapping(),
                _ => throw new InvalidOperationException(
                    $"Unsupported default GUID format '{_mySqlSingletonOptions.DefaultGuidFormat}'."),
            },
        };

        if (ReferenceEquals(mapping, s_uuidMapping))
        {
            return s_uuidGuidMapping;
        }

        return mapping.ClrType == typeof(string)
            ? (RelationalTypeMapping)mapping.WithComposedConverter(new GuidToStringConverter())
            : mapping;
    }

    private RelationalTypeMapping GetUuidMapping()
    {
        MySqlMariaDbUuidSupport.EnsureSupported(
            _mySqlSingletonOptions.Profile
            ?? throw new InvalidOperationException("The server profile is not initialized."));

        return s_uuidMapping;
    }

    private static StringTypeMapping CreateStringMapping(
        RelationalTypeMappingInfo mappingInfo,
        string? normalizedStoreType
    )
    {
        var explicitTextMapping = normalizedStoreType switch
        {
            "tinytext" => s_tinyTextMapping,
            "text" => s_textMapping,
            "mediumtext" => s_mediumTextMapping,
            "longtext" => s_stringMapping,
            _ => null,
        };

        if (explicitTextMapping is not null)
        {
            return (StringTypeMapping)explicitTextMapping;
        }

        var size = mappingInfo.Size
            ?? (mappingInfo.IsKeyOrIndex
                ? DefaultKeyOrIndexLength
                : null);

        var isFixedLength =
            (mappingInfo.IsFixedLength == true || normalizedStoreType == "char")
            && size is > 0;

        if (size == 36
            && normalizedStoreType is "char" or "varchar")
        {
            return new MySqlGuidStringTypeMapping(
                $"{normalizedStoreType}(36)",
                normalizedStoreType == "char"
                    ? DbType.StringFixedLength
                    : DbType.String,
                size.Value,
                useKeyComparison: mappingInfo.IsKeyOrIndex);
        }

        if (isFixedLength)
        {
            return new MySqlStringTypeMapping(
                $"char({size})",
                DbType.StringFixedLength,
                unicode: true,
                size,
                useKeyComparison: mappingInfo.IsKeyOrIndex);
        }

        if (normalizedStoreType is null
            && size > MaximumUtf8Mb4VarCharLength)
        {
            return (StringTypeMapping)s_stringMapping;
        }

        return size is > 0
            ? new MySqlStringTypeMapping(
                $"varchar({size.Value})",
                DbType.String,
                unicode: true,
                size.Value,
                useKeyComparison: mappingInfo.IsKeyOrIndex)
            : new MySqlStringTypeMapping(
                "longtext",
                DbType.String,
                unicode: true,
                useKeyComparison: mappingInfo.IsKeyOrIndex);
    }

    private static ByteArrayTypeMapping CreateByteArrayMapping(
        RelationalTypeMappingInfo mappingInfo,
        string? normalizedStoreType
    )
    {
        var explicitBlobMapping = normalizedStoreType switch
        {
            "tinyblob" => s_tinyBlobMapping,
            "blob" => s_blobMapping,
            "mediumblob" => s_mediumBlobMapping,
            "longblob" => s_byteArrayMapping,
            _ => null,
        };

        if (explicitBlobMapping is not null)
        {
            return (ByteArrayTypeMapping)explicitBlobMapping;
        }

        var size = mappingInfo.Size
            ?? (mappingInfo.IsKeyOrIndex
                ? DefaultKeyOrIndexLength
                : null);

        if (normalizedStoreType == "binary"
            && !string.IsNullOrWhiteSpace(mappingInfo.StoreTypeName))
        {
            return new MySqlBinaryByteArrayTypeMapping(
                mappingInfo.StoreTypeName,
                size);
        }

        var storeSize =
            size == 16
            && normalizedStoreType is null
                ? 17
                : size;

        // MySqlConnector's Binary16 mode materializes every implicit 16-byte
        // binary column as Guid. VARBINARY(17) still stores a 16-byte payload
        // without padding or extra data, while keeping ordinary byte[] and
        // Guid-to-byte converters on the driver's binary-reader path.
        var storeType = storeSize is > 0
            ? $"varbinary({storeSize.Value})"
            : "longblob";

        return new ByteArrayTypeMapping(
            storeType,
            DbType.Binary,
            storeSize is > 0
                ? storeSize
                : null);
    }

    private static DecimalTypeMapping CreateDecimalMapping(
        RelationalTypeMappingInfo mappingInfo
    )
    {
        if (!string.IsNullOrWhiteSpace(mappingInfo.StoreTypeName))
        {
            return new DecimalTypeMapping(
                mappingInfo.StoreTypeName,
                DbType.Decimal,
                mappingInfo.Precision,
                mappingInfo.Scale);
        }

        var precision = mappingInfo.Precision;
        var scale = mappingInfo.Scale;
        var storeType = CreateDecimalStoreType(precision, scale);

        return new DecimalTypeMapping(storeType, DbType.Decimal, precision, scale);
    }

    private static string CreateDecimalStoreType(
        int? precision,
        int? scale
    )
    {
        if (precision is null
            && scale is null)
        {
            return $"decimal({DefaultDecimalPrecision},{DefaultDecimalScale})";
        }

        if (precision is not null
            && scale is not null)
        {
            return $"decimal({precision.Value},{scale.Value})";
        }

        return precision is not null
            ? $"decimal({precision.Value})"
            : $"decimal({DefaultDecimalPrecision},{scale!.Value})";
    }

    private static MySqlDateTimeTypeMapping CreateDateTimeMapping(
        RelationalTypeMappingInfo mappingInfo,
        string? normalizedStoreType = null
    )
    {
        if (!string.IsNullOrWhiteSpace(mappingInfo.StoreTypeName))
        {
            return new MySqlDateTimeTypeMapping(mappingInfo.StoreTypeName);
        }

        var precision = MySqlTemporalLiteralFormatter.ValidatePrecision(
            mappingInfo.Precision ?? DefaultDateTimePrecision);

        var storeTypeBase = normalizedStoreType == "timestamp"
            ? "timestamp"
            : "datetime";

        return new MySqlDateTimeTypeMapping($"{storeTypeBase}({precision})");
    }

    private static MySqlTimeOnlyTypeMapping CreateTimeOnlyMapping(
        RelationalTypeMappingInfo mappingInfo
    )
    {
        if (!string.IsNullOrWhiteSpace(mappingInfo.StoreTypeName))
        {
            return new MySqlTimeOnlyTypeMapping(
                mappingInfo.StoreTypeName,
                MySqlTemporalLiteralFormatter.ParsePrecision(mappingInfo.StoreTypeName));
        }

        if (mappingInfo.Precision is null)
        {
            return s_timeOnlyMapping;
        }

        var precision = mappingInfo.Precision ?? DefaultTimePrecision;

        return new MySqlTimeOnlyTypeMapping($"time({precision})", precision);
    }

    private static MySqlTimeSpanTypeMapping CreateTimeSpanMapping(
        RelationalTypeMappingInfo mappingInfo
    )
    {
        if (!string.IsNullOrWhiteSpace(mappingInfo.StoreTypeName))
        {
            return new MySqlTimeSpanTypeMapping(
                mappingInfo.StoreTypeName,
                MySqlTemporalLiteralFormatter.ParsePrecision(mappingInfo.StoreTypeName));
        }

        if (mappingInfo.Precision is null)
        {
            return s_timeSpanMapping;
        }

        var precision = mappingInfo.Precision ?? DefaultTimePrecision;

        return new MySqlTimeSpanTypeMapping($"time({precision})", precision);
    }
}
