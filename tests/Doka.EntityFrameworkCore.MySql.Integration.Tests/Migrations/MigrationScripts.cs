namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>Names the two migration scripts generated for one engine.</summary>
/// <param name="Normal">The path of the script that applies every migration once.</param>
/// <param name="Idempotent">The path of the script that can run against any migration state.</param>
internal sealed record MigrationScripts(
    string Normal,
    string Idempotent
);
