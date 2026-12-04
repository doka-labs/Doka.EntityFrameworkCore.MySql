namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlNetTopologySuiteMethodCallTranslator
{
    private static readonly MethodInfo s_asTextMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.AsText), Type.EmptyTypes)!;

    private static readonly MethodInfo s_asBinaryMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.AsBinary), Type.EmptyTypes)!;

    private static readonly MethodInfo s_toTextMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.ToText), Type.EmptyTypes)!;

    private static readonly MethodInfo s_toBinaryMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.ToBinary), Type.EmptyTypes)!;

    private static readonly MethodInfo s_containsMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.Contains), [typeof(Geometry)])!;

    private static readonly MethodInfo s_withinMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.Within), [typeof(Geometry)])!;

    private static readonly MethodInfo s_intersectsMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.Intersects), [typeof(Geometry)])!;

    private static readonly MethodInfo s_disjointMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.Disjoint), [typeof(Geometry)])!;

    private static readonly MethodInfo s_overlapsMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.Overlaps), [typeof(Geometry)])!;

    private static readonly MethodInfo s_touchesMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.Touches), [typeof(Geometry)])!;

    private static readonly MethodInfo s_crossesMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.Crosses), [typeof(Geometry)])!;

    private static readonly MethodInfo s_equalsTopologicallyMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.EqualsTopologically), [typeof(Geometry)])!;

    private static readonly MethodInfo s_coversMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.Covers), [typeof(Geometry)])!;

    private static readonly MethodInfo s_coveredByMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.CoveredBy), [typeof(Geometry)])!;

    private static readonly MethodInfo s_distanceMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.Distance), [typeof(Geometry)])!;

    private static readonly MethodInfo s_isWithinDistanceMethod =
        typeof(Geometry).GetRuntimeMethod(
            nameof(Geometry.IsWithinDistance),
            [
                typeof(Geometry),
                typeof(double),
            ])!;

    private static readonly MethodInfo s_bufferMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.Buffer), [typeof(double)])!;

    private static readonly MethodInfo s_bufferWithQuadrantSegmentsMethod =
        typeof(Geometry).GetRuntimeMethod(
            nameof(Geometry.Buffer),
            [
                typeof(double),
                typeof(int),
            ])!;

    private static readonly MethodInfo s_convexHullMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.ConvexHull), Type.EmptyTypes)!;

    private static readonly MethodInfo s_intersectionMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.Intersection), [typeof(Geometry)])!;

    private static readonly MethodInfo s_unionMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.Union), [typeof(Geometry)])!;

    private static readonly MethodInfo s_unionVoidMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.Union), Type.EmptyTypes)!;

    private static readonly MethodInfo s_differenceMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.Difference), [typeof(Geometry)])!;

    private static readonly MethodInfo s_symmetricDifferenceMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.SymmetricDifference), [typeof(Geometry)])!;

    private static readonly MethodInfo s_relatePatternMethod =
        typeof(Geometry).GetRuntimeMethod(
            nameof(Geometry.Relate),
            [
                typeof(Geometry),
                typeof(string),
            ])!;

    private static readonly MethodInfo s_getGeometryNMethod =
        typeof(Geometry).GetRuntimeMethod(nameof(Geometry.GetGeometryN), [typeof(int)])!;

    private static readonly MethodInfo s_getPointNMethod =
        typeof(LineString).GetRuntimeMethod(nameof(LineString.GetPointN), [typeof(int)])!;

    private static readonly MethodInfo s_getInteriorRingNMethod =
        typeof(Polygon).GetRuntimeMethod(nameof(Polygon.GetInteriorRingN), [typeof(int)])!;

    private static readonly MethodInfo s_enumerableElementAtMethod = typeof(Enumerable)
        .GetMethods()
        .Single(method => method is { Name: nameof(Enumerable.ElementAt), IsGenericMethodDefinition: true }
            && method.GetParameters() is [_, { ParameterType: { } indexType }]
            && indexType == typeof(int));

    private static readonly MethodInfo s_distanceSphereMethod =
        typeof(MySqlNetTopologySuiteDbFunctionsExtensions).GetRuntimeMethod(
            nameof(MySqlNetTopologySuiteDbFunctionsExtensions.DistanceSphere),
            [
                typeof(DbFunctions),
                typeof(Point),
                typeof(Point),
            ])!;

    private static readonly MethodInfo s_mbrContainsMethod =
        typeof(MySqlNetTopologySuiteDbFunctionsExtensions).GetRuntimeMethod(
            nameof(MySqlNetTopologySuiteDbFunctionsExtensions.MbrContains),
            [
                typeof(DbFunctions),
                typeof(Geometry),
                typeof(Geometry),
            ])!;

    private static readonly MethodInfo s_mbrWithinMethod =
        typeof(MySqlNetTopologySuiteDbFunctionsExtensions).GetRuntimeMethod(
            nameof(MySqlNetTopologySuiteDbFunctionsExtensions.MbrWithin),
            [
                typeof(DbFunctions),
                typeof(Geometry),
                typeof(Geometry),
            ])!;

    private static readonly MethodInfo s_mbrIntersectsMethod =
        typeof(MySqlNetTopologySuiteDbFunctionsExtensions).GetRuntimeMethod(
            nameof(MySqlNetTopologySuiteDbFunctionsExtensions.MbrIntersects),
            [
                typeof(DbFunctions),
                typeof(Geometry),
                typeof(Geometry),
            ])!;

    private static readonly MethodInfo s_mbrOverlapsMethod =
        typeof(MySqlNetTopologySuiteDbFunctionsExtensions).GetRuntimeMethod(
            nameof(MySqlNetTopologySuiteDbFunctionsExtensions.MbrOverlaps),
            [
                typeof(DbFunctions),
                typeof(Geometry),
                typeof(Geometry),
            ])!;

    private static readonly MethodInfo s_mbrDisjointMethod =
        typeof(MySqlNetTopologySuiteDbFunctionsExtensions).GetRuntimeMethod(
            nameof(MySqlNetTopologySuiteDbFunctionsExtensions.MbrDisjoint),
            [
                typeof(DbFunctions),
                typeof(Geometry),
                typeof(Geometry),
            ])!;

    private static readonly Dictionary<MethodInfo, string> s_booleanInstanceFunctions = new()
    {
        [s_containsMethod] = "ST_Contains",
        [s_withinMethod] = "ST_Within",
        [s_intersectsMethod] = "ST_Intersects",
        [s_disjointMethod] = "ST_Disjoint",
        [s_overlapsMethod] = "ST_Overlaps",
        [s_touchesMethod] = "ST_Touches",
        [s_equalsTopologicallyMethod] = "ST_Equals",
    };

    private static readonly Dictionary<MethodInfo, string> s_geometryInstanceFunctions = new()
    {
        [s_bufferMethod] = "ST_Buffer",
        [s_convexHullMethod] = "ST_ConvexHull",
        [s_intersectionMethod] = "ST_Intersection",
        [s_unionMethod] = "ST_Union",
        [s_differenceMethod] = "ST_Difference",
        [s_symmetricDifferenceMethod] = "ST_SymDifference",
    };
}
