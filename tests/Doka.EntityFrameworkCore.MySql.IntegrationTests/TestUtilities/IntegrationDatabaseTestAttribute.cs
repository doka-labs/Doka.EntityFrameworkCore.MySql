namespace Doka.EntityFrameworkCore.MySql.IntegrationTests;

/// <summary>
/// Marks a class that needs the shared integration server session during execution.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
internal sealed class IntegrationDatabaseTestAttribute : Attribute { }
