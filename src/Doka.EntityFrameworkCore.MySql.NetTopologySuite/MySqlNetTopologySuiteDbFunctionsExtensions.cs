namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// Adds the approved provider-specific spatial helper functions to <see cref="EF.Functions" />.
/// </summary>
public static class MySqlNetTopologySuiteDbFunctionsExtensions
{
    /// <summary>
    /// Translates to <c>ST_Distance_Sphere(left, right)</c>, the spherical distance between two
    /// longitude/latitude points.
    /// </summary>
    /// <param name="_">The <see cref="DbFunctions" /> instance.</param>
    /// <param name="left">The first point.</param>
    /// <param name="right">The second point.</param>
    /// <returns>The distance in meters.</returns>
    /// <remarks>Both operands must satisfy the server's geometry and SRID rules.</remarks>

    // WHY: Preserve the public extension metadata and XML member layout; C#14 blocks add exported marker types.
    // ReSharper disable once ConvertToExtensionBlock
    public static double DistanceSphere(
        this DbFunctions _,
        Point left,
        Point right
    ) => throw CreateClientUsageException(nameof(DistanceSphere));

    /// <summary>
    /// Translates to <c>MBRContains(left, right)</c>, which tests whether the minimum bounding rectangle of
    /// <paramref name="left" /> contains the minimum bounding rectangle of <paramref name="right" />.
    /// </summary>
    /// <param name="_">The <see cref="DbFunctions" /> instance.</param>
    /// <param name="left">The first geometry.</param>
    /// <param name="right">The second geometry.</param>
    /// <returns><c>true</c> if the bounding rectangles satisfy the predicate.</returns>
    /// <remarks>
    /// The predicate compares bounding rectangles, not the exact shapes; the NetTopologySuite instance method
    /// <c>Contains</c> translates to the shape predicate. Both operands must satisfy the server's geometry and
    /// SRID rules.
    /// </remarks>
    public static bool MbrContains(
        this DbFunctions _,
        Geometry left,
        Geometry right
    ) => throw CreateClientUsageException(nameof(MbrContains));

    /// <summary>
    /// Translates to <c>MBRWithin(left, right)</c>, which tests whether the minimum bounding rectangle of
    /// <paramref name="left" /> lies within the minimum bounding rectangle of <paramref name="right" />.
    /// </summary>
    /// <param name="_">The <see cref="DbFunctions" /> instance.</param>
    /// <param name="left">The first geometry.</param>
    /// <param name="right">The second geometry.</param>
    /// <returns><c>true</c> if the bounding rectangles satisfy the predicate.</returns>
    /// <remarks>
    /// The predicate compares bounding rectangles, not the exact shapes; the NetTopologySuite instance method
    /// <c>Within</c> translates to the shape predicate. Both operands must satisfy the server's geometry and
    /// SRID rules.
    /// </remarks>
    public static bool MbrWithin(
        this DbFunctions _,
        Geometry left,
        Geometry right
    ) => throw CreateClientUsageException(nameof(MbrWithin));

    /// <summary>
    /// Translates to <c>MBRIntersects(left, right)</c>, which tests whether the minimum bounding rectangle of
    /// <paramref name="left" /> intersects the minimum bounding rectangle of <paramref name="right" />.
    /// </summary>
    /// <param name="_">The <see cref="DbFunctions" /> instance.</param>
    /// <param name="left">The first geometry.</param>
    /// <param name="right">The second geometry.</param>
    /// <returns><c>true</c> if the bounding rectangles satisfy the predicate.</returns>
    /// <remarks>
    /// The predicate compares bounding rectangles, not the exact shapes; the NetTopologySuite instance method
    /// <c>Intersects</c> translates to the shape predicate. Both operands must satisfy the server's geometry and
    /// SRID rules.
    /// </remarks>
    public static bool MbrIntersects(
        this DbFunctions _,
        Geometry left,
        Geometry right
    ) => throw CreateClientUsageException(nameof(MbrIntersects));

    /// <summary>
    /// Translates to <c>MBROverlaps(left, right)</c>, which tests whether the minimum bounding rectangle of
    /// <paramref name="left" /> overlaps the minimum bounding rectangle of <paramref name="right" />.
    /// </summary>
    /// <param name="_">The <see cref="DbFunctions" /> instance.</param>
    /// <param name="left">The first geometry.</param>
    /// <param name="right">The second geometry.</param>
    /// <returns><c>true</c> if the bounding rectangles satisfy the predicate.</returns>
    /// <remarks>
    /// The predicate compares bounding rectangles, not the exact shapes; the NetTopologySuite instance method
    /// <c>Overlaps</c> translates to the shape predicate. Both operands must satisfy the server's geometry and
    /// SRID rules.
    /// </remarks>
    public static bool MbrOverlaps(
        this DbFunctions _,
        Geometry left,
        Geometry right
    ) => throw CreateClientUsageException(nameof(MbrOverlaps));

    /// <summary>
    /// Translates to <c>MBRDisjoint(left, right)</c>, which tests whether the minimum bounding rectangle of
    /// <paramref name="left" /> is disjoint from the minimum bounding rectangle of <paramref name="right" />.
    /// </summary>
    /// <param name="_">The <see cref="DbFunctions" /> instance.</param>
    /// <param name="left">The first geometry.</param>
    /// <param name="right">The second geometry.</param>
    /// <returns><c>true</c> if the bounding rectangles satisfy the predicate.</returns>
    /// <remarks>
    /// The predicate compares bounding rectangles, not the exact shapes; the NetTopologySuite instance method
    /// <c>Disjoint</c> translates to the shape predicate. Both operands must satisfy the server's geometry and
    /// SRID rules.
    /// </remarks>
    public static bool MbrDisjoint(
        this DbFunctions _,
        Geometry left,
        Geometry right
    ) => throw CreateClientUsageException(nameof(MbrDisjoint));

    private static InvalidOperationException CreateClientUsageException(
        string methodName
    )
    {
        return new InvalidOperationException(
            $"The spatial helper '{methodName}' is only supported inside LINQ queries translated by Entity Framework Core.");
    }
}
