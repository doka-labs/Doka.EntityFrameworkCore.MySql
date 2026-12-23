namespace Doka.EntityFrameworkCore.MySql;

/// <summary>Creates complete column definitions for statements that restate an existing column.</summary>
internal static class MySqlColumnDefinitionOperations
{
    /// <summary>Creates the definition of a mapped column, including its provider annotations.</summary>
    public static AddColumnOperation Create(
        IColumn column
    )
    {
        var definition = new AddColumnOperation
        {
            Schema = column.Table.Schema,
            Table = column.Table.Name,
            Name = column.Name,
            ClrType = column.ProviderClrType,
            ColumnType = column.StoreType,
            IsNullable = column.IsNullable,
            DefaultValue = column.DefaultValue,
            DefaultValueSql = column.DefaultValueSql,
            ComputedColumnSql = column.ComputedColumnSql,
            IsStored = column.IsStored,
            Comment = column.Comment,
            Collation = column.Collation,
            Precision = column.Precision,
            Scale = column.Scale,
            IsUnicode = column.IsUnicode,
            IsFixedLength = column.IsFixedLength,
            MaxLength = column.MaxLength,
        };

        CopyAnnotations(column, definition);

        return definition;
    }

    /// <summary>Creates the definition a column had before an alteration, under the name it has now.</summary>
    public static AddColumnOperation CreateOriginal(
        AlterColumnOperation alteration
    )
    {
        var original = alteration.OldColumn;
        var definition = new AddColumnOperation
        {
            Schema = alteration.Schema,
            Table = alteration.Table,
            Name = alteration.Name,
            ClrType = original.ClrType,
            ColumnType = original.ColumnType,
            IsNullable = original.IsNullable,
            IsRowVersion = original.IsRowVersion,
            DefaultValue = original.DefaultValue,
            DefaultValueSql = original.DefaultValueSql,
            ComputedColumnSql = original.ComputedColumnSql,
            IsStored = original.IsStored,
            Comment = original.Comment,
            Collation = original.Collation,
            Precision = original.Precision,
            Scale = original.Scale,
            IsUnicode = original.IsUnicode,
            IsFixedLength = original.IsFixedLength,
            MaxLength = original.MaxLength,
        };

        CopyAnnotations(original, definition);

        return definition;
    }

    private static void CopyAnnotations(
        IAnnotatable source,
        AddColumnOperation definition
    )
    {
        foreach (var annotation in source.GetAnnotations())
        {
            definition.AddAnnotation(annotation.Name, annotation.Value);
        }
    }
}
