namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

public sealed partial class MySqlDefensiveValidationTests
{
    [Theory]
    [InlineData("utf8mb4_bin; SELECT 'injected'")]
    [InlineData("utf8mb4_unicode_ci\u00e9")]
    public void Query_generation_rejects_invalid_collation_tokens(
        string collation
    )
    {
        // Arrange
        using var context = CreateContext();

        // Act
        var query = context
            .Set<DefensiveEntity>()
            .Where(entity => EF.Functions.Collate(entity.Name, collation) == "value");

        var exception = Assert.Throws<InvalidOperationException>(query.ToQueryString);

        // Assert
        Assert.Contains(MySqlAnnotationNames.Collation, exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(collation, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Query_generation_accepts_valid_collation_token()
    {
        // Arrange
        using var context = CreateContext();

        // Act
        var sql = context
            .Set<DefensiveEntity>()
            .Where(entity => EF.Functions.Collate(entity.Name, "utf8mb4_bin") == "value")
            .ToQueryString();

        // Assert
        Assert.Contains("COLLATE utf8mb4_bin", sql, StringComparison.Ordinal);
    }

    // -- JSON path property name escaping --
    //
    // The provider routes JSON path segments through MySqlQuerySqlGenerator's
    // EscapeJsonPathPropertyName instance method. Simple ASCII-identifier names
    // ([_A-Za-z][_A-Za-z0-9]*) pass through unquoted so the generator can emit
    // `$.Name` directly. Anything else flows through BuildQuotedJsonPathSegment
    // which wraps the segment in JSON-path double quotes (`"..."`) and applies
    // JSON-level escapes for `"` and `\`. The complete path subsequently flows
    // through MySqlSqlLiteralGenerator, so the SQL parser never gets a chance to
    // reinterpret those backslashes under a different sql_mode.

    [Theory]
    [InlineData("normal")]
    [InlineData("_underscore_first")]
    [InlineData("Camel123")]
    [InlineData("ALL_CAPS_42")]
    public void JsonScalar_path_passes_simple_identifiers_through_unquoted(
        string input
    )
    {
        // Arrange
        var expected = input;

        // Act
        var actual = InvokeEscape(input);

        // Assert
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("with space", "\"with space\"")]
    [InlineData("dash-name", "\"dash-name\"")]
    [InlineData("1leading_digit", "\"1leading_digit\"")]
    [InlineData("apo'stroph", "\"apo'stroph\"")]
    [InlineData("", "\"\"")]
    public void JsonScalar_path_wraps_non_identifier_names_in_json_quotes(
        string input,
        string expected
    )
    {
        // Arrange
        var propertyName = input;

        // Act
        var actual = InvokeEscape(propertyName);

        // Assert
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("has\"quote", "\"has\\\"quote\"")]
    [InlineData("has\\back", "\"has\\\\back\"")]
    [InlineData("\"\\", "\"\\\"\\\\\"")]
    public void JsonScalar_path_applies_json_level_escaping_before_sql_literal_generation(
        string input,
        string expected
    )
    {
        // Arrange
        var propertyName = input;

        // Act
        var actual = InvokeEscape(propertyName);

        // Assert
        Assert.Equal(expected, actual);
    }

    private static string InvokeEscape(
        string propertyName
    )
    {
        using var context = CreateContext();
        var generator = context
            .GetService<IQuerySqlGeneratorFactory>()
            .Create();

        var method = generator
            .GetType()
            .GetMethod(
                "EscapeJsonPathPropertyName",
                BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(method);

        return (string)method.Invoke(null, [propertyName])!;
    }
}
