namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

/// <summary>
/// Activates an upstream flaky-test skip after the complete provider matrix proved
/// deterministic SaveChanges behavior.
/// </summary>
public sealed partial class AdHocMiscellaneousQueryMySqlTest
{
    [Fact]
    public override Task SaveChangesAsync_accepts_changes_with_ConfigureAwait_true()
        => base.SaveChangesAsync_accepts_changes_with_ConfigureAwait_true();
}
