namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>Recreates the explicit ClientGuid metadata serialized by older snapshots.</summary>
public sealed class LegacyGuidSqlDefaultDesignContext : GuidSqlDefaultDesignContextBase
{
    /// <summary>Creates the legacy snapshot model.</summary>
    public LegacyGuidSqlDefaultDesignContext(
        DbContextOptions<LegacyGuidSqlDefaultDesignContext> options
    ) : base(options) { }

    /// <inheritdoc />
    protected override bool UseExplicitClientGuid => true;
}
