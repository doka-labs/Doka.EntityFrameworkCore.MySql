namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlQuerySqlGenerator
{
    /// <summary>
    /// Translates JSON scalar path expressions to MySQL / MariaDB syntax with type-aware
    /// coercion so the column value the .NET shaper reads matches the type the shaper
    /// expects from <c>RelationalTypeMapping.GetDataReaderMethod()</c>.
    /// <list type="bullet">
    /// <item>Element-collection / nested-JSON mapping -> raw <c>JSON_EXTRACT</c>
    /// (returns JSON text; downstream JSON-aware shaper handles parsing).</item>
    /// <item><see cref="string" /> -> <c>JSON_UNQUOTE(JSON_EXTRACT(...))</c> to strip the
    /// JSON-text surrounding quotes.</item>
    /// <item><see cref="bool" /> -> <c>(JSON_EXTRACT(...) = TRUE)</c>; MySQL and MariaDB
    /// have no <c>CAST ... AS BOOL</c> / <c>BIT</c> grammar, so a boolean comparison
    /// produces a TINYINT 0/1 that <c>reader.GetBoolean</c> reads natively.</item>
    /// <item>Numeric and temporal mappings -> an engine-aware <c>CAST</c> that preserves
    /// SQL <c>NULL</c> and matches the data-reader type expected by EF Core.</item>
    /// <item><see cref="byte" /> arrays -> <c>FROM_BASE64</c> because JSON stores the value
    /// as Base64 text while relational comparisons use binary literals.</item>
    /// </list>
    /// When the path contains a non-constant array index (a SQL expression rather than a
    /// literal integer), the path is emitted via <c>CONCAT</c> so the dynamic expression
    /// lives OUTSIDE the JSON path string literal:
    /// <c>JSON_EXTRACT(col, CONCAT('$[', CAST(expr AS CHAR), '].Name'))</c>. The base
    /// implementation would inline the SQL expression verbatim inside the path string and
    /// trip <c>Invalid JSON path expression</c> against both engines.
    /// </summary>
    protected override Expression VisitJsonScalar(
        JsonScalarExpression jsonScalarExpression
    )
    {
        ArgumentNullException.ThrowIfNull(jsonScalarExpression);

        var path = jsonScalarExpression.Path;

        if (path.Count == 0)
        {
            Visit(jsonScalarExpression.Json);
            return jsonScalarExpression;
        }

        var typeMapping = jsonScalarExpression.TypeMapping;
        var modelClrType = typeMapping?.ClrType;
        var modelNonNullable = modelClrType is null
            ? null
            : Nullable.GetUnderlyingType(modelClrType) ?? modelClrType;

        var hasConverter = typeMapping?.Converter is not null;

        // bool: emit `(JSON_EXTRACT(...) = TRUE)`. The boolean-comparison result is TINYINT
        // 0/1 which the shaper's reader.GetBoolean consumes natively. Two guard rails:
        // (1) skip for value-converted properties (TypeMapping.Converter set) -- for a bool
        // stored as int 0/1 the SQL must produce the int value the converter then maps to
        // bool on the .NET side; wrapping with `(=TRUE)` shortcircuits to 0/1 before the
        // converter sees the raw stored value. (2) skip for element-collection mappings
        // (structural-JSON path; raw JSON_EXTRACT below feeds the JSON-aware shaper).
        if (modelNonNullable == typeof(bool)
            && !hasConverter
            && typeMapping?.ElementTypeMapping is null)
        {
            Sql.Append("(");
            EmitJsonExtract(jsonScalarExpression);
            Sql.Append(" = TRUE)");
            return jsonScalarExpression;
        }

        if (TryEmitCastJsonScalar(jsonScalarExpression, typeMapping)
            || TryEmitBinaryJsonScalar(jsonScalarExpression, typeMapping, modelNonNullable))
        {
            return jsonScalarExpression;
        }

        if (modelNonNullable == typeof(string)
            && typeMapping?.ElementTypeMapping is null)
        {
            Sql.Append("CASE WHEN JSON_TYPE(");
            EmitJsonExtract(jsonScalarExpression);
            Sql.Append(") = 'NULL' THEN NULL ELSE JSON_UNQUOTE(");
            EmitJsonExtract(jsonScalarExpression);
            Sql.Append(") END");
            return jsonScalarExpression;
        }

        // Default path: always JSON_UNQUOTE. The earlier branches (bool wrapper + CAST
        // path) cover every CLR type whose JSON representation is a non-string primitive
        // (boolean, number). Everything that reaches here was serialized into JSON as a
        // string and the .NET shaper needs the unquoted text form: string,
        // DateTimeOffset (e.g. `"2000-01-01 12:34:56-08:00"`), char and
        // custom-converter types with string provider mapping. NOTE: JSON_VALUE would
        // give NULL-safe semantics for JSON null (vs JSON_UNQUOTE's returning the string
        // "null") but it returns SQL NULL on non-scalar JSON values (objects, arrays) --
        // and the EF Core shaper for JSON-owned-entity projections routes through
        // JsonScalarExpression too, expecting the raw JSON-text of the owned object/array.
        // Keep JSON_UNQUOTE+JSON_EXTRACT here so owned-entity projections continue to
        // receive the JSON-text payload they need.
        Sql.Append("JSON_UNQUOTE(");
        EmitJsonExtract(jsonScalarExpression);
        Sql.Append(")");
        return jsonScalarExpression;
    }

    /// <summary>Reads a JSON number or boolean as its typed SQL value; returns <see langword="false" /> for types without a CAST target.</summary>
    private bool TryEmitCastJsonScalar(
        JsonScalarExpression jsonScalarExpression,
        RelationalTypeMapping? typeMapping
    )
    {
        // Non-string non-bool primitives that have a known MySQL CAST target: wrap in
        // CAST so the reader sees a typed value matching its GetXxx expectation. Driven
        // by TypeMapping.StoreType (storage SQL type, post-converter) rather than ClrType
        // -- enum/bool/etc with int storage all want CAST AS SIGNED regardless of the
        // model-side type. The CAST target maps the MySQL column type into the narrower
        // CAST grammar accepted by both engines (SIGNED, UNSIGNED, DECIMAL(p,s), DOUBLE).
        // Engine-conditional reader choice:
        //   - MariaDB uses JSON_VALUE which gives both NULL-safety (JSON null -> SQL
        //     NULL) and correct bool coercion (CAST of MariaDB's JSON_VALUE(true)=1;
        //     CAST of JSON_EXTRACT(true) returns 0 on MariaDB because JSON_EXTRACT
        //     preserves the JSON-text form).
        //   - MySQL has the opposite asymmetry: CAST(JSON_VALUE(true)) returns 0 (text
        //     "true" coerced to int), CAST(JSON_EXTRACT(true)) returns 1 (preserves
        //     JSON-bool primitive). MySQL also CAST'es JSON null to 0 (not NULL) which
        //     breaks `WHERE x.NullableInt != null` predicates. Keep JSON_EXTRACT for
        //     the bool-via-int-converter correctness AND wrap the CAST in
        //     `CASE WHEN JSON_TYPE(...) = 'NULL' THEN NULL ELSE CAST(...) END` so JSON
        //     null propagates as SQL NULL through the predicate translation.
        if (typeMapping?.ElementTypeMapping is null
            && typeMapping is not null
            && JsonScalarCastTarget(typeMapping.StoreType) is { } cast)
        {
            var usesJsonTextSemantics =
                Profile.GetSupport(ProviderCapability.JsonColumns) == ProviderSupportStatus.Emulated;

            if (usesJsonTextSemantics)
            {
                Sql.Append("CAST(");
                EmitJsonScalarRead(jsonScalarExpression);
                Sql
                    .Append(" AS ")
                    .Append(cast.Target)
                    .Append(")");
            }
            else
            {
                Sql.Append("CASE WHEN JSON_TYPE(");
                EmitJsonExtract(jsonScalarExpression);
                Sql.Append(") = 'NULL' THEN NULL ELSE CAST(");
                if (cast.NeedsUnquote)
                {
                    Sql.Append("JSON_UNQUOTE(");
                }

                EmitJsonExtract(jsonScalarExpression);

                if (cast.NeedsUnquote)
                {
                    Sql.Append(")");
                }

                Sql
                    .Append(" AS ")
                    .Append(cast.Target)
                    .Append(") END");
            }

            return true;
        }

        return false;
    }

    /// <summary>Reads base64 bytes and binary GUIDs in their stored binary form; returns <see langword="false" /> for other types.</summary>
    private bool TryEmitBinaryJsonScalar(
        JsonScalarExpression jsonScalarExpression,
        RelationalTypeMapping? typeMapping,
        Type? modelNonNullable
    )
    {
        // byte[] case: JSON storage is a base64-encoded string ("AQID" for new byte[]
        // {1,2,3}). The .NET reader expects binary bytes and EF Core's predicate
        // translator emits binary literals (`X'010203'`) for byte[] constants -- those
        // do not compare against a base64 text result. Wrap with FROM_BASE64 to decode
        // the JSON string into the binary form both engines compare against the
        // X'HEX' literal correctly. Cross-engine: FROM_BASE64 works on MySQL 8.4 and
        // MariaDB 11.8.
        if (modelNonNullable == typeof(byte[]))
        {
            Sql.Append("FROM_BASE64(JSON_UNQUOTE(");
            EmitJsonExtract(jsonScalarExpression);
            Sql.Append("))");
            return true;
        }

        // Binary GUID columns use the RFC 4122 byte order configured for
        // MySqlConnector's Binary16 mode. JSON stores the same value as canonical
        // text, so rebuild the byte sequence before comparison or materialization.
        if (modelNonNullable == typeof(Guid)
            && typeMapping?.StoreType.StartsWith("binary", StringComparison.OrdinalIgnoreCase) == true)
        {
            Sql.Append("UNHEX(REPLACE(JSON_UNQUOTE(");
            EmitJsonExtract(jsonScalarExpression);
            Sql.Append("), '-', ''))");
            return true;
        }

        return false;
    }

    /// <summary>
    /// Reads a JSON scalar with NULL-safe semantics: emits <c>JSON_VALUE(json, '$.path')</c>
    /// when the path is a literal string (returns SQL NULL for JSON null), or falls back
    /// to <c>JSON_UNQUOTE(JSON_EXTRACT(json, CONCAT(...)))</c> when the path carries a
    /// non-constant array index (MySQL rejects <c>JSON_VALUE</c> with a <c>CONCAT</c>
    /// path argument; MariaDB accepts both). Both forms produce the unquoted text value
    /// of a JSON primitive at the path, which the surrounding context (raw projection,
    /// CAST) consumes uniformly.
    /// </summary>
    private void EmitJsonScalarRead(
        JsonScalarExpression jsonScalarExpression
    )
    {
        if (HasDynamicArrayIndex(jsonScalarExpression.Path))
        {
            Sql.Append("JSON_UNQUOTE(");
            EmitJsonExtract(jsonScalarExpression);
            Sql.Append(")");
            return;
        }

        Sql.Append("JSON_VALUE(");
        Visit(jsonScalarExpression.Json);
        Sql.Append(", ");
        AppendStaticJsonPath(jsonScalarExpression.Path);
        Sql.Append(")");
    }

    /// <summary>
    /// Maps a column-level MySQL <c>StoreType</c> string to the CAST target a JSON scalar
    /// projection wraps the <c>JSON_EXTRACT</c> call in. Returns <see langword="null" /> for
    /// store types where no CAST is needed -- string-shaped types fall through to
    /// <c>JSON_UNQUOTE</c>; <c>json</c> stays raw; <c>tinyint(1)</c>/<c>bit(1)</c> are the
    /// boolean shape handled by the earlier <c>(= TRUE)</c> branch; binary store types are
    /// handled by the <c>FROM_BASE64</c> branch.
    /// </summary>
    private static JsonScalarCast? JsonScalarCastTarget(
        string storeType
    )
    {
        var lower = storeType.ToLowerInvariant();

        // Strip trailing UNSIGNED suffix so the base type-name switch finds the matching
        // numeric family; UNSIGNED then drives the CAST-target selection.
        var unsigned = lower.EndsWith(" unsigned", StringComparison.Ordinal);

        var baseType = unsigned
            ? lower[..^" unsigned".Length]
                .TrimEnd()
            : lower;

        // Strip trailing parameter list `(p,s)` / `(N)` so e.g. `decimal(10,2)` matches
        // `decimal`; the original storeType is reused verbatim when the CAST target needs
        // the precision (DECIMAL, DATETIME, TIME).
        var parenIndex = baseType.IndexOf('(');
        var simpleType = parenIndex >= 0
            ? baseType[..parenIndex]
            : baseType;

        var precisionSuffix = parenIndex >= 0
            ? storeType[storeType.IndexOf('(')..(storeType.IndexOf(')') + 1)]
            : null;

        return simpleType switch
        {
            "tinyint" or "smallint" or "mediumint" or "int" or "integer" or "bigint" or "year"
                => new JsonScalarCast(
                    unsigned
                        ? "UNSIGNED"
                        : "SIGNED",
                    NeedsUnquote: false),
            "decimal" or "numeric" or "fixed" or "dec"

                // Preserve the precision/scale from the store type so the reader gets a
                // DECIMAL with the same shape as the underlying column.
                => new JsonScalarCast(
                    precisionSuffix is null
                        ? "DECIMAL"
                        : "DECIMAL" + precisionSuffix,
                    NeedsUnquote: false),
            "float" or "double" or "real"

                // Both engines accept CAST AS DOUBLE for any floating-point storage; reader
                // GetFloat narrows the DOUBLE to float losslessly within the original range.
                => new JsonScalarCast("DOUBLE", NeedsUnquote: false),
            "datetime" or "timestamp"

                // Stored as JSON string "2023-01-01T00:00:00..."; UNQUOTE first to strip
                // the surrounding double quotes before MySQL parses it as a temporal
                // literal. Precision suffix preserved so DATETIME(6) round-trips
                // microseconds.
                => new JsonScalarCast(
                    precisionSuffix is null
                        ? "DATETIME"
                        : "DATETIME" + precisionSuffix,
                    NeedsUnquote: true),
            "date"
                => new JsonScalarCast("DATE", NeedsUnquote: true),
            "time"
                => new JsonScalarCast(
                    precisionSuffix is null
                        ? "TIME"
                        : "TIME" + precisionSuffix,
                    NeedsUnquote: true),
            _ => null,
        };
    }

    /// <summary>
    /// Holds the CAST target token (e.g. <c>SIGNED</c>, <c>DECIMAL(10,2)</c>,
    /// <c>DATETIME(6)</c>) plus a flag indicating whether the source expression must go
    /// through <c>JSON_UNQUOTE</c> first. Numeric types do not need UNQUOTE (JSON_EXTRACT
    /// returns the numeric value as a JSON number without quotes); temporal types DO need
    /// UNQUOTE because they are stored as JSON strings (e.g. <c>"2023-01-01T00:00:00"</c>).
    /// </summary>
    private readonly record struct JsonScalarCast(
        string Target,
        bool NeedsUnquote
    );
}
