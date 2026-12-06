namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// Provides typed, read-only access to Doka metadata on EF Core migration
/// operations without exposing provider annotation identities.
/// </summary>
public static class MySqlMigrationOperationExtensions
{
    /// <summary>
    /// Creates an immutable snapshot of supported Doka metadata attached to an
    /// EF Core migration operation.
    /// </summary>
    /// <param name="operation">The migration operation to inspect.</param>
    /// <returns>The typed provider metadata snapshot.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="operation" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Known provider metadata is malformed or attached to an incompatible
    /// operation shape.
    /// </exception>
    public static MySqlMigrationOperationMetadata GetMySqlMigrationMetadata(
        this MigrationOperation operation
    ) => MySqlMigrationOperationMetadata.Create(operation);
}
