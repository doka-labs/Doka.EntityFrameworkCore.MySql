namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlNetTopologySuiteMethodCallTranslator
{
    /// <summary>Translates spatial relations between two geometries; returns <see langword="null" /> for any other method.</summary>
    private SqlExpression? TranslateRelation(
        SqlExpression? instance,
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments
    )
    {
        if (method == s_coversMethod
            && instance is not null)
        {
            return TranslateCovers(instance, arguments[0]);
        }

        if (method == s_coveredByMethod
            && instance is not null)
        {
            return TranslateCovers(arguments[0], instance);
        }

        if (method == s_crossesMethod
            && instance is not null)
        {
            return _supportsMariaDbSpatialFunctions
                ? TranslateMariaDbCrosses(instance, arguments[0])
                : TranslateFunction(
                    "ST_Crosses",
                    typeof(bool),
                    s_boolMapping,
                    [
                        instance,
                        arguments[0],
                    ]);
        }

        if (method == s_relatePatternMethod
            && instance is not null)
        {
            if (!_supportsMariaDbSpatialFunctions)
            {
                MySqlLoggerMessages.MissingSpatialTranslation(_logger, "Geometry.Relate");
                return null;
            }

            return TranslateFunction(
                "ST_Relate",
                typeof(bool),
                s_boolMapping,
                [
                    instance,
                    arguments[0],
                    arguments[1],
                ]);
        }

        if (s_booleanInstanceFunctions.TryGetValue(method, out var booleanFunctionName)
            && instance is not null)
        {
            return TranslateFunction(
                booleanFunctionName,
                typeof(bool),
                s_boolMapping,
                [
                    instance,
                    arguments[0],
                ]);
        }

        return null;
    }

    private SqlExpression TranslateCovers(
        SqlExpression coveringGeometry,
        SqlExpression coveredGeometry
    )
    {
        if (_supportsMariaDbSpatialFunctions)
        {
            // MariaDB exposes DE-9IM relation matching but no ST_Covers function.
            // The four OGC covers patterns include interior, boundary, and equality
            // cases without relying on MariaDB's incomplete mixed-dimension difference.
            return s_coversPatterns
                .Select(pattern => TranslateFunction(
                    "ST_Relate",
                    typeof(bool),
                    s_boolMapping,
                    [
                        coveringGeometry,
                        coveredGeometry,
                        _sqlExpressionFactory.Constant(pattern, s_stringMapping),
                    ]))
                .Aggregate(_sqlExpressionFactory.OrElse);
        }

        var difference = TranslateGeometryFunction(
            "ST_Difference",
            typeof(Geometry),
            [
                coveredGeometry,
                coveringGeometry,
            ]);

        return TranslateFunction("ST_IsEmpty", typeof(bool), s_boolMapping, [difference]);
    }

    private SqlExpression TranslateMariaDbCrosses(
        SqlExpression left,
        SqlExpression right
    )
    {
        var leftDimension = TranslateFunction("ST_Dimension", typeof(int), s_intMapping, [left]);
        var rightDimension = TranslateFunction("ST_Dimension", typeof(int), s_intMapping, [right]);

        // Guard nulls before dimensional dispatch; otherwise every UNKNOWN
        // condition falls through to the non-null false fallback. Keep all
        // seven pairs explicit so this stays auditable one-for-one against the
        // version-pinned NetTopologySuite Crosses table in D-012.
        return _sqlExpressionFactory.Case(
            [
                new CaseWhenClause(
                    _sqlExpressionFactory.OrElse(
                        _sqlExpressionFactory.IsNull(left),
                        _sqlExpressionFactory.IsNull(right)),
                    _sqlExpressionFactory.Constant(null, typeof(bool), s_boolMapping)),
                new CaseWhenClause(HasDimensions(0, 1), Relates("T*T******")),
                new CaseWhenClause(HasDimensions(0, 2), Relates("T*T******")),
                new CaseWhenClause(HasDimensions(1, 0), Relates("T*****T**")),
                new CaseWhenClause(HasDimensions(1, 1), Relates("0********")),
                new CaseWhenClause(HasDimensions(1, 2), Relates("T*T******")),
                new CaseWhenClause(HasDimensions(2, 0), Relates("T*****T**")),
                new CaseWhenClause(HasDimensions(2, 1), Relates("T*****T**")),
            ],
            _sqlExpressionFactory.Constant(false, s_boolMapping));

        SqlExpression HasDimensions(
            int leftValue,
            int rightValue
        ) => _sqlExpressionFactory.AndAlso(
            _sqlExpressionFactory.Equal(
                leftDimension,
                _sqlExpressionFactory.Constant(leftValue, s_intMapping)),
            _sqlExpressionFactory.Equal(
                rightDimension,
                _sqlExpressionFactory.Constant(rightValue, s_intMapping)));

        SqlExpression Relates(
            string pattern
        ) => TranslateFunction(
            "ST_Relate",
            typeof(bool),
            s_boolMapping,
            [
                left,
                right,
                _sqlExpressionFactory.Constant(pattern, s_stringMapping),
            ]);
    }
}
