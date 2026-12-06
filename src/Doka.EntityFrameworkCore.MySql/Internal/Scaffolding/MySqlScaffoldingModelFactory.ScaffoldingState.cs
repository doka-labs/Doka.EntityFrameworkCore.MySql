namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlScaffoldingModelFactory
{
    /// <summary>Holds the builders and name registries one reverse-engineering run shares between its steps.</summary>
    private sealed class ScaffoldingState
    {
        public ScaffoldingState(
            DatabaseModel databaseModel
        )
        {
            DatabaseModel = databaseModel;

            // WHY: Every step visits tables in name order; sorting once keeps the passes consistent.
            SortedTables = databaseModel
                .Tables
                .OrderBy(table => table.Name, StringComparer.Ordinal)
                .ToList();
        }

        public DatabaseModel DatabaseModel { get; }

        public ModelBuilder ModelBuilder { get; } = new(new ConventionSet());

        public List<DatabaseTable> SortedTables { get; }

        public HashSet<string> EntityNames { get; } = new(StringComparer.Ordinal);

        public Dictionary<DatabaseTable, HashSet<string>> PropertyNamesByEntity { get; } = [];

        public Dictionary<DatabaseTable, EntityTypeBuilder> EntityBuilders { get; } = [];

        public Dictionary<(DatabaseTable Table, DatabaseColumn Column), PropertyBuilder>
            EntityPropertyBuilders { get; } = [];

        public HashSet<(DatabaseTable Table, DatabaseColumn Column)> SkippedColumns { get; } = [];
    }
}
