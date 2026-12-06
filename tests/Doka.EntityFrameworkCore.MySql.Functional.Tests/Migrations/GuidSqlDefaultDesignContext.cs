namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>Supplies default-bearing Guid keys to the snapshot and designer pipeline.</summary>
public sealed class GuidSqlDefaultDesignContext : GuidSqlDefaultDesignContextBase
{
    /// <summary>Creates the implicit store-generated Guid model.</summary>
    public GuidSqlDefaultDesignContext(
        DbContextOptions<GuidSqlDefaultDesignContext> options
    ) : base(options) { }

    /// <inheritdoc />
    protected override bool UseExplicitClientGuid => false;
}
