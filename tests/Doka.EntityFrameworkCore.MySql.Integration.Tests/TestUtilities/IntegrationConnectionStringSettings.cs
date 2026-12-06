namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

internal static class IntegrationConnectionStringSettings
{
    public const string MySql80Variable = "DOKA_MYSQL80_CONNECTION_STRING";
    public const string MySql84Variable = "DOKA_MYSQL84_CONNECTION_STRING";
    public const string MySql97Variable = "DOKA_MYSQL97_CONNECTION_STRING";
    public const string MariaDb1011Variable = "DOKA_MARIADB1011_CONNECTION_STRING";
    public const string MariaDb114Variable = "DOKA_MARIADB114_CONNECTION_STRING";
    public const string MariaDb118Variable = "DOKA_MARIADB118_CONNECTION_STRING";
    public const string MariaDb123Variable = "DOKA_MARIADB123_CONNECTION_STRING";

    public static string? MySql80ConnectionString => Environment.GetEnvironmentVariable(MySql80Variable);
    public static string? MySql84ConnectionString => Environment.GetEnvironmentVariable(MySql84Variable);
    public static string? MySql97ConnectionString => Environment.GetEnvironmentVariable(MySql97Variable);
    public static string? MariaDb1011ConnectionString => Environment.GetEnvironmentVariable(MariaDb1011Variable);
    public static string? MariaDb114ConnectionString => Environment.GetEnvironmentVariable(MariaDb114Variable);
    public static string? MariaDb118ConnectionString => Environment.GetEnvironmentVariable(MariaDb118Variable);
    public static string? MariaDb123ConnectionString => Environment.GetEnvironmentVariable(MariaDb123Variable);
}
