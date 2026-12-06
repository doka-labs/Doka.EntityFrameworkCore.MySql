namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlNetTopologySuiteMethodCallTranslator : IMethodCallTranslator
{
    private static readonly BoolTypeMapping s_boolMapping = new("tinyint(1)", DbType.Boolean);
    private static readonly DoubleTypeMapping s_doubleMapping = new("double", DbType.Double);
    private static readonly IntTypeMapping s_intMapping = new("int", DbType.Int32);
    private static readonly StringTypeMapping s_stringMapping = new("longtext", DbType.String, unicode: true);
    private static readonly ByteArrayTypeMapping s_binaryMapping = new("longblob", DbType.Binary);

    private static readonly string[] s_coversPatterns =
    [
        "T*****FF*",
        "*T****FF*",
        "***T**FF*",
        "****T*FF*",
    ];

    private readonly ILogger _logger;

    private readonly ISqlExpressionFactory _sqlExpressionFactory;
    private readonly bool _supportsBufferStrategies;
    private readonly bool _supportsMariaDbSpatialFunctions;
    private readonly IRelationalTypeMappingSource _typeMappingSource;

    public MySqlNetTopologySuiteMethodCallTranslator(
        ISqlExpressionFactory sqlExpressionFactory,
        IRelationalTypeMappingSource typeMappingSource,
        ILogger logger,
        bool supportsMariaDbSpatialFunctions,
        bool supportsBufferStrategies
    )
    {
        _sqlExpressionFactory = sqlExpressionFactory ?? throw new ArgumentNullException(nameof(sqlExpressionFactory));
        _typeMappingSource = typeMappingSource ?? throw new ArgumentNullException(nameof(typeMappingSource));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _supportsMariaDbSpatialFunctions = supportsMariaDbSpatialFunctions;
        _supportsBufferStrategies = supportsBufferStrategies;
    }

    public SqlExpression? Translate(
        SqlExpression? instance,
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments,
        IDiagnosticsLogger<DbLoggerCategory.Query> logger
    )
    {
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(logger);

        var translated = TranslateSerialization(instance, method)
            ?? TranslateMeasurement(instance, method, arguments)
            ?? TranslateElementAccess(instance, method, arguments)
            ?? TranslateRelation(instance, method, arguments)
            ?? TranslateGeometryOperation(instance, method, arguments)
            ?? TranslateDbFunction(method, arguments);

        if (translated is not null)
        {
            return translated;
        }

        if (IsSpatialMethod(method))
        {
            MySqlLoggerMessages.MissingSpatialTranslation(_logger, $"{method.DeclaringType?.Name}.{method.Name}");
        }

        return null;
    }

    /// <summary>Translates the text and binary serialization methods; returns <see langword="null" /> for any other method.</summary>
    private SqlExpression? TranslateSerialization(
        SqlExpression? instance,
        MethodInfo method
    )
    {
        if (method is { } textMethod
            && (textMethod == s_asTextMethod || textMethod == s_toTextMethod)
            && instance is not null)
        {
            return TranslateFunction("ST_AsText", typeof(string), s_stringMapping, [instance]);
        }

        if (method is { } binaryMethod
            && (binaryMethod == s_asBinaryMethod || binaryMethod == s_toBinaryMethod)
            && instance is not null)
        {
            return TranslateFunction("ST_AsBinary", typeof(byte[]), s_binaryMapping, [instance]);
        }

        return null;
    }

    /// <summary>Translates distance, buffer and union; returns <see langword="null" /> for any other method.</summary>
    private SqlExpression? TranslateMeasurement(
        SqlExpression? instance,
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments
    )
    {
        if (method == s_distanceMethod
            && instance is not null)
        {
            WarnIfStaticSridMismatch(instance, arguments[0]);
            var alignedArgument = AlignStaticGeometrySrid(instance, arguments[0]);

            return TranslateFunction(
                "ST_Distance",
                typeof(double),
                s_doubleMapping,
                [
                    instance,
                    alignedArgument,
                ]);
        }

        if (method == s_isWithinDistanceMethod
            && instance is not null)
        {
            var distance = TranslateFunction(
                "ST_Distance",
                typeof(double),
                s_doubleMapping,
                [
                    instance,
                    arguments[0],
                ]);

            return _sqlExpressionFactory.LessThanOrEqual(distance, arguments[1]);
        }

        if (method == s_bufferWithQuadrantSegmentsMethod
            && instance is not null)
        {
            if (!_supportsBufferStrategies)
            {
                MySqlLoggerMessages.MissingSpatialTranslation(
                    _logger,
                    "Geometry.Buffer(Double, Int32) requires MySQL ST_Buffer_Strategy");

                return null;
            }

            return TranslateBufferWithQuadrantSegments(instance, arguments);
        }

        if (method == s_unionVoidMethod
            && instance is not null)
        {
            // MySQL exposes only the binary ST_Union form. Unioning a geometry
            // with itself provides the same unary topological cleanup semantics.
            return TranslateGeometryFunction(
                "ST_Union",
                method.ReturnType,
                [
                    instance,
                    instance,
                ]);
        }

        return null;
    }

    /// <summary>Translates indexed access to elements of a geometry; returns <see langword="null" /> for any other method.</summary>
    private SqlExpression? TranslateElementAccess(
        SqlExpression? instance,
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments
    )
    {
        if (method == s_getGeometryNMethod
            && instance is not null)
        {
            return TranslateOneBasedGeometryElement("ST_GeometryN", method.ReturnType, instance, arguments[0]);
        }

        if (method == s_getPointNMethod
            && instance is not null)
        {
            return TranslateOneBasedGeometryElement("ST_PointN", method.ReturnType, instance, arguments[0]);
        }

        if (method == s_getInteriorRingNMethod
            && instance is not null)
        {
            return TranslateOneBasedGeometryElement("ST_InteriorRingN", method.ReturnType, instance, arguments[0]);
        }

        if (method.IsGenericMethod
            && method.GetGenericMethodDefinition() == s_enumerableElementAtMethod
            && method.ReturnType == typeof(Geometry)
            && arguments is [var collection, var index])
        {
            return TranslateOneBasedGeometryElement("ST_GeometryN", method.ReturnType, collection, index);
        }

        return null;
    }

    /// <summary>Translates instance methods that return a geometry; returns <see langword="null" /> for any other method.</summary>
    private SqlExpression? TranslateGeometryOperation(
        SqlExpression? instance,
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments
    )
    {
        if (s_geometryInstanceFunctions.TryGetValue(method, out var geometryFunctionName)
            && instance is not null)
        {
            return TranslateGeometryFunction(
                geometryFunctionName,
                method.ReturnType,
                [
                    instance,
                    .. arguments,
                ]);
        }

        return null;
    }

    /// <summary>Translates the EF.Functions spatial methods; returns <see langword="null" /> for any other method.</summary>
    private SqlExpression? TranslateDbFunction(
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments
    )
    {
        if (method == s_distanceSphereMethod)
        {
            return TranslateFunction(
                "ST_Distance_Sphere",
                typeof(double),
                s_doubleMapping,
                [
                    arguments[1],
                    arguments[2],
                ]);
        }

        if (method == s_mbrContainsMethod)
        {
            return TranslateFunction(
                "MBRContains",
                typeof(bool),
                s_boolMapping,
                [
                    arguments[1],
                    arguments[2],
                ]);
        }

        if (method == s_mbrWithinMethod)
        {
            return TranslateFunction(
                "MBRWithin",
                typeof(bool),
                s_boolMapping,
                [
                    arguments[1],
                    arguments[2],
                ]);
        }

        if (method == s_mbrIntersectsMethod)
        {
            return TranslateFunction(
                "MBRIntersects",
                typeof(bool),
                s_boolMapping,
                [
                    arguments[1],
                    arguments[2],
                ]);
        }

        if (method == s_mbrOverlapsMethod)
        {
            return TranslateFunction(
                "MBROverlaps",
                typeof(bool),
                s_boolMapping,
                [
                    arguments[1],
                    arguments[2],
                ]);
        }

        if (method == s_mbrDisjointMethod)
        {
            return TranslateFunction(
                "MBRDisjoint",
                typeof(bool),
                s_boolMapping,
                [
                    arguments[1],
                    arguments[2],
                ]);
        }

        return null;
    }

    private SqlExpression TranslateBufferWithQuadrantSegments(
        SqlExpression instance,
        IReadOnlyList<SqlExpression> arguments
    )
    {
        var pointsPerCircle = _sqlExpressionFactory.Multiply(
            arguments[1],
            _sqlExpressionFactory.Constant(4, s_intMapping));

        var strategyName = typeof(Point).IsAssignableFrom(instance.Type)
            || typeof(MultiPoint).IsAssignableFrom(instance.Type)
                ? "point_circle"
                : "join_round";

        var strategy = TranslateFunction(
            "ST_Buffer_Strategy",
            typeof(byte[]),
            s_binaryMapping,
            [
                _sqlExpressionFactory.Constant(strategyName, s_stringMapping),
                pointsPerCircle,
            ]);

        return TranslateGeometryFunction(
            "ST_Buffer",
            returnType: typeof(Geometry),
            [
                instance,
                arguments[0],
                strategy,
            ]);
    }

    private SqlExpression TranslateOneBasedGeometryElement(
        string functionName,
        Type returnType,
        SqlExpression instance,
        SqlExpression zeroBasedIndex
    ) => TranslateGeometryFunction(
        functionName,
        returnType,
        [
            instance,
            _sqlExpressionFactory.Add(zeroBasedIndex, _sqlExpressionFactory.Constant(1, s_intMapping)),
        ]);

    private SqlExpression TranslateGeometryFunction(
        string functionName,
        Type returnType,
        IReadOnlyList<SqlExpression> arguments
    )
    {
        var typeMapping = _typeMappingSource.FindMapping(returnType)
            ?? arguments
                .Select(argument => argument.TypeMapping)
                .OfType<RelationalTypeMapping>()
                .FirstOrDefault();

        return TranslateFunction(functionName, returnType, typeMapping, arguments);
    }

    private SqlExpression TranslateFunction(
        string functionName,
        Type returnType,
        RelationalTypeMapping? typeMapping,
        IReadOnlyList<SqlExpression> arguments
    ) => _sqlExpressionFactory.Function(
        functionName,
        arguments,
        nullable: true,
        argumentsPropagateNullability: Enumerable
            .Repeat(true, arguments.Count)
            .ToArray(),
        returnType,
        typeMapping);

    private static bool IsSpatialMethod(
        MethodInfo method
    )
    {
        if (method.DeclaringType is null)
        {
            return false;
        }

        return typeof(Geometry).IsAssignableFrom(method.DeclaringType)
            || method.DeclaringType == typeof(MySqlNetTopologySuiteDbFunctionsExtensions);
    }
}
