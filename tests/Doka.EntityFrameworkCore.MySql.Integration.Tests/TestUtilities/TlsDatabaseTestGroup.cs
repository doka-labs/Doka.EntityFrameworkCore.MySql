namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Serializes tests that own isolated TLS-enabled database containers.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class TlsDatabaseTestGroup : ICollectionFixture<TlsDatabaseFixture>
{
    /// <summary>
    /// Gets the xUnit collection name used by TLS contract tests.
    /// </summary>
    public const string Name = "tls-integration-database";
}
