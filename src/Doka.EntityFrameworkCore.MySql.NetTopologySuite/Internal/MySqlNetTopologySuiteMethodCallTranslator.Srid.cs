namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlNetTopologySuiteMethodCallTranslator
{
    private SqlExpression AlignStaticGeometrySrid(
        SqlExpression referenceGeometry,
        SqlExpression geometry
    )
    {
        if (geometry is not SqlConstantExpression)
        {
            return geometry;
        }

        var referenceSrid = TranslateFunction("ST_SRID", typeof(int), s_intMapping, [referenceGeometry]);

        if (_supportsMariaDbSpatialFunctions)
        {
            // MariaDB's ST_SRID is getter-only. Reconstructing the same WKB with the
            // reference SRID preserves coordinates while using MariaDB's documented
            // optional-SRID constructor.
            var binary = TranslateFunction("ST_AsWKB", typeof(byte[]), s_binaryMapping, [geometry]);

            return TranslateGeometryFunction(
                "ST_GeomFromWKB",
                geometry.Type,
                [
                    binary,
                    referenceSrid,
                ]);
        }

        return TranslateGeometryFunction(
            "ST_SRID",
            geometry.Type,
            [
                geometry,
                referenceSrid,
            ]);
    }

    /// <summary>
    /// Best-effort static SRID-mismatch detection. When BOTH operands of
    /// <c>Geometry.Distance</c> are SQL-time constants whose CLR value carries
    /// a non-zero SRID, the translator compares them and emits
    /// <see cref="MySqlEventId.SpatialSridMismatchDetected" /> on divergence.
    /// Mismatches between two columns, or between a column and a runtime-derived
    /// geometry, escape this check (the translator has no per-column SRID
    /// metadata at hand); D-012 documents the limitation alongside the warning.
    /// </summary>
    private void WarnIfStaticSridMismatch(
        SqlExpression first,
        SqlExpression second
    )
    {
        var firstSrid = TryReadStaticSrid(first);
        var secondSrid = TryReadStaticSrid(second);

        if (firstSrid is null
            || secondSrid is null
            || firstSrid == secondSrid)
        {
            return;
        }

        MySqlLoggerMessages.SpatialSridMismatchDetected(_logger, firstSrid.Value, secondSrid.Value);
    }

    private static int? TryReadStaticSrid(
        SqlExpression expression
    )
    {
        if (expression is SqlConstantExpression { Value: Geometry geometry })
        {
            return geometry.SRID;
        }

        if (expression is ColumnExpression { Column: { } column })
        {
            var property = column
                .PropertyMappings
                .Select(mapping => mapping.Property)
                .FirstOrDefault();

            if (property?.FindAnnotation(MySqlAnnotationNames.SpatialReferenceSystemId)
                    ?.Value is int columnSrid)
            {
                return columnSrid;
            }
        }

        return null;
    }
}
