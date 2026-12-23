namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// Describes one statement that renames columns of a table and restates every
/// column whose expression reads a renamed column.
/// </summary>
internal sealed class MySqlColumnRenamePlan
{
    private MySqlColumnRenamePlan(
        ColumnRename[] renames,
        ColumnOperation[] dependents,
        RenameColumnOperation[] combinedOperations
    )
    {
        Renames = renames;
        Dependents = dependents;
        CombinedOperations = combinedOperations;
    }

    /// <summary>Gets the effective renames, each from the existing to the final column name.</summary>
    public ColumnRename[] Renames { get; }

    /// <summary>Gets the definitions to restate under their final column names.</summary>
    public ColumnOperation[] Dependents { get; }

    /// <summary>Gets the later rename operations whose effect the statement already contains.</summary>
    public RenameColumnOperation[] CombinedOperations { get; }

    /// <summary>
    /// Creates the plan for a rename, or returns <see langword="null" /> when no
    /// column expression reads a renamed column.
    /// </summary>
    /// <param name="operation">The rename that starts the statement.</param>
    /// <param name="following">The operations that run after the rename, in order.</param>
    /// <param name="table">The table in the target model, or <see langword="null" /> when it is not mapped.</param>
    public static MySqlColumnRenamePlan? Create(
        RenameColumnOperation operation,
        IReadOnlyList<MigrationOperation> following,
        ITable? table
    )
    {
        var combinedOperations = FindCombinableRenames(operation, following);
        var renames = ComposeRenames([operation, .. combinedOperations]);
        var pendingNames = FindPendingNames(operation, following, combinedOperations);
        var candidates = FindExpressionColumns(operation, following, pendingNames, table);
        var dependents = SelectDependents(candidates, renames);

        return dependents.Length == 0
            ? null
            : new MySqlColumnRenamePlan(renames, dependents, combinedOperations);
    }

    /// <summary>Finds the renames of the same table that no other kind of change separates from the first.</summary>
    private static RenameColumnOperation[] FindCombinableRenames(
        RenameColumnOperation operation,
        IReadOnlyList<MigrationOperation> following
    ) => following
        .TakeWhile(static next => next is RenameColumnOperation or RenameIndexOperation)
        .OfType<RenameColumnOperation>()
        .Where(next => IsSameTable(operation, next.Table, next.Schema))
        .ToArray();

    /// <summary>Reduces consecutive renames to their net effect, because one statement applies them all.</summary>
    private static ColumnRename[] ComposeRenames(
        RenameColumnOperation[] operations
    )
    {
        List<ColumnRename> renames = [];

        foreach (var operation in operations)
        {
            var earlier = renames.FindIndex(rename => IsSameColumn(rename.NewName, operation.Name));

            if (earlier < 0)
            {
                renames.Add(new ColumnRename(operation.Name, operation.NewName));
            }
            else
            {
                renames[earlier] = renames[earlier] with { NewName = operation.NewName };
            }
        }

        return renames
            .Where(static rename => !string.Equals(rename.Name, rename.NewName, StringComparison.Ordinal))
            .ToArray();
    }

    /// <summary>Finds the column names of the table that only a later operation creates.</summary>
    private static string[] FindPendingNames(
        RenameColumnOperation operation,
        IReadOnlyList<MigrationOperation> following,
        RenameColumnOperation[] combinedOperations
    ) => following
        .Select(next => next switch
        {
            AddColumnOperation add when IsSameTable(operation, add.Table, add.Schema) => add.Name,
            RenameColumnOperation rename when IsSameTable(operation, rename.Table, rename.Schema)
                && !combinedOperations.Contains(rename) => rename.NewName,
            _ => null,
        })
        .OfType<string>()
        .ToArray();

    private static List<ExpressionColumn> FindExpressionColumns(
        RenameColumnOperation operation,
        IReadOnlyList<MigrationOperation> following,
        IReadOnlyList<string> pendingNames,
        ITable? table
    )
    {
        // WHY: An alteration of a pending column names a column that does not exist yet.
        var alterations = following
            .OfType<AlterColumnOperation>()
            .Where(alteration => IsSameTable(operation, alteration.Table, alteration.Schema)
                && !pendingNames.Any(name => IsSameColumn(name, alteration.Name)))
            .DistinctBy(static alteration => alteration.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var columns = alterations
            .Where(static alteration => HasExpression(
                alteration.OldColumn.ComputedColumnSql,
                alteration.OldColumn.DefaultValueSql))
            .Select(alteration => CreateAlteredColumn(alteration, pendingNames))
            .ToList();

        if (table is null)
        {
            return columns;
        }

        // WHY: EF Core emits no alteration for a column whose expression text stays the same,
        // for example one that reads the renamed column through another generated column.
        columns.AddRange(
            table
                .Columns
                .Where(column => !alterations.Any(alteration => IsSameColumn(alteration.Name, column.Name))
                    && !pendingNames.Any(name => IsSameColumn(name, column.Name)))
                .Where(static column => HasExpression(column.ComputedColumnSql, column.DefaultValueSql))
                .Select(static column => new ExpressionColumn(
                    column.Name,
                    IsGenerated(column.ComputedColumnSql),
                    [GetExpression(column.ComputedColumnSql, column.DefaultValueSql)],
                    () => MySqlColumnDefinitionOperations.Create(column))));

        return columns;
    }

    private static ExpressionColumn CreateAlteredColumn(
        AlterColumnOperation alteration,
        IReadOnlyList<string> pendingNames
    )
    {
        var original = alteration.OldColumn;

        return new ExpressionColumn(
            alteration.Name,
            IsGenerated(original.ComputedColumnSql),
            [
                GetExpression(original.ComputedColumnSql, original.DefaultValueSql),
                GetExpression(alteration.ComputedColumnSql, alteration.DefaultValueSql),
            ],
            () => CreateAlteredDefinition(alteration, pendingNames));
    }

    /// <summary>Creates the definition an altered column has between the rename and its own alteration.</summary>
    private static ColumnOperation CreateAlteredDefinition(
        AlterColumnOperation alteration,
        IReadOnlyList<string> pendingNames
    )
    {
        if (!IsGenerated(alteration.OldColumn.ComputedColumnSql))
        {
            // WHY: The alteration restores the default after it has replaced existing NULL values.
            // Restating the final definition here would apply NOT NULL before that replacement.
            var withoutDefault = MySqlColumnDefinitionOperations.CreateOriginal(alteration);
            withoutDefault.DefaultValueSql = null;

            return withoutDefault;
        }

        if (!MySqlMigrationsSqlGenerator.RequiresGeneratedColumnRecreation(alteration)
            && !Reads(GetExpression(alteration.ComputedColumnSql, alteration.DefaultValueSql), pendingNames))
        {
            return alteration;
        }

        // WHY: The final definition is not possible yet. A constant removes the dependency
        // until the alteration that follows writes the final definition.
        var placeholder = MySqlColumnDefinitionOperations.CreateOriginal(alteration);
        placeholder.ComputedColumnSql = "NULL";
        placeholder.IsNullable = true;

        return placeholder;
    }

    /// <summary>Selects the columns that read a renamed column directly or through other generated columns.</summary>
    private static ColumnOperation[] SelectDependents(
        List<ExpressionColumn> candidates,
        ColumnRename[] renames
    )
    {
        List<ExpressionColumn> selected = [];
        var names = renames
            .SelectMany(static rename => new[] { rename.Name, rename.NewName })
            .ToArray();

        while (names.Length > 0)
        {
            var renamedOrRestated = names;
            var readers = candidates
                .Where(candidate => candidate.Expressions.Any(expression => Reads(expression, renamedOrRestated)))
                .ToArray();

            selected.AddRange(readers);
            candidates = candidates
                .Except(readers)
                .ToList();

            // WHY: The server follows a rename through generated columns only. Restating a
            // column for its default leaves the columns that read it valid.
            names = readers
                .Where(static reader => reader.WasGenerated)
                .Select(static reader => reader.Name)
                .ToArray();
        }

        return selected
            .Select(static column => column.CreateDefinition())
            .ToArray();
    }

    /// <summary>
    /// Returns whether an SQL expression contains one of the names as a complete word.
    /// </summary>
    private static bool Reads(
        string expression,
        IReadOnlyList<string> names
    ) => names.Any(name => ContainsIdentifier(expression, name.Replace("`", "``", StringComparison.Ordinal)));

    private static bool ContainsIdentifier(
        string expression,
        string identifier
    )
    {
        // WHY: The expression is SQL written by the application. A match inside a string literal only
        // restates one more column with its own definition; a missed column would fail the migration.
        var start = expression.IndexOf(identifier, StringComparison.OrdinalIgnoreCase);

        while (start >= 0)
        {
            var end = start + identifier.Length;

            if ((start == 0 || !IsIdentifierCharacter(expression[start - 1]))
                && (end == expression.Length || !IsIdentifierCharacter(expression[end])))
            {
                return true;
            }

            start = expression.IndexOf(identifier, start + 1, StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    private static bool IsIdentifierCharacter(
        char character
    ) => char.IsLetterOrDigit(character) || character is '_' or '$';

    private static bool HasExpression(
        string? computedColumnSql,
        string? defaultValueSql
    ) => GetExpression(computedColumnSql, defaultValueSql) != string.Empty;

    private static bool IsGenerated(
        string? computedColumnSql
    ) => !string.IsNullOrWhiteSpace(computedColumnSql);

    private static string GetExpression(
        string? computedColumnSql,
        string? defaultValueSql
    ) => (IsGenerated(computedColumnSql)
            ? computedColumnSql
            : defaultValueSql)
        ?? string.Empty;

    private static bool IsSameTable(
        RenameColumnOperation operation,
        string table,
        string? schema
    ) => string.Equals(operation.Table, table, StringComparison.Ordinal)
        && string.Equals(operation.Schema, schema, StringComparison.Ordinal);

    /// <summary>Compares column names as the server does, without regard to case.</summary>
    private static bool IsSameColumn(
        string left,
        string right
    ) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    /// <summary>Describes the rename of one column.</summary>
    /// <param name="Name">The existing column name.</param>
    /// <param name="NewName">The final column name.</param>
    internal sealed record ColumnRename(
        string Name,
        string NewName
    );

    /// <summary>Describes one existing column with an expression.</summary>
    /// <param name="Name">The final column name.</param>
    /// <param name="WasGenerated">Whether the existing column is generated rather than defaulted.</param>
    /// <param name="Expressions">The existing expression and, if it changes, the final one.</param>
    /// <param name="CreateDefinition">
    /// Creates the definition to restate. It runs for dependent columns only, because a runtime model
    /// holds no complete definitions and a plain rename does not need them.
    /// </param>
    private sealed record ExpressionColumn(
        string Name,
        bool WasGenerated,
        IReadOnlyList<string> Expressions,
        Func<ColumnOperation> CreateDefinition
    );
}
