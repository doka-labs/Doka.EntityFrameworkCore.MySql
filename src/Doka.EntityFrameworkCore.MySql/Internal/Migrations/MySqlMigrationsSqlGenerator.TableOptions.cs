namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlMigrationsSqlGenerator
{
    /// <summary>Writes the changed table comment in the SQL mode scope its literal needs.</summary>
    private void AppendTableComment(
        AlterTableOperation operation,
        MigrationCommandListBuilder builder
    )
    {
        var requiresCommentSqlModeScope = RequiresDdlCommentSqlModeScope(operation.Comment);
        if (requiresCommentSqlModeScope)
        {
            AppendDdlCommentSqlModeScopeStart(builder);
        }

        builder
            .Append("ALTER TABLE ")
            .Append(DelimitMigrationIdentifier(operation.Name, operation.Schema))
            .Append(" COMMENT = ")
            .Append(MySqlSqlLiteralGenerator.GenerateDdlComment(operation.Comment ?? string.Empty))
            .AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);

        if (requiresCommentSqlModeScope)
        {
            AppendDdlCommentSqlModeScopeEnd(builder);
        }

        EndStatement(builder);
    }

    private void AppendTableOptionTransition(
        AlterTableOperation operation,
        MigrationCommandListBuilder builder
    )
    {
        var targetCharSet = GetValidatedOptionalIdentifierAnnotation(
            operation,
            MySqlAnnotationNames.CharSet);

        var sourceCharSet = GetValidatedOptionalIdentifierAnnotation(
            operation.OldTable,
            MySqlAnnotationNames.CharSet);

        var targetCollation = GetValidatedTableCollation(operation);
        var sourceCollation = GetValidatedTableCollation(operation.OldTable);
        var targetStorageEngine = GetValidatedOptionalIdentifierAnnotation(
            operation,
            MySqlAnnotationNames.StorageEngine);

        var sourceStorageEngine = GetValidatedOptionalIdentifierAnnotation(
            operation.OldTable,
            MySqlAnnotationNames.StorageEngine);

        ValidateCharacterSetAndCollation(targetCharSet, targetCollation);
        ValidateCharacterSetAndCollation(sourceCharSet, sourceCollation);

        var charSetChanged = !string.Equals(
            targetCharSet,
            sourceCharSet,
            StringComparison.OrdinalIgnoreCase);

        var collationChanged = !string.Equals(
            targetCollation,
            sourceCollation,
            StringComparison.OrdinalIgnoreCase);

        var storageEngineChanged = !string.Equals(
            targetStorageEngine,
            sourceStorageEngine,
            StringComparison.OrdinalIgnoreCase);

        var appendCollation = collationChanged
            || (charSetChanged && targetCollation is not null);

        if (!charSetChanged
            && !collationChanged
            && !storageEngineChanged)
        {
            return;
        }

        if (charSetChanged && targetCharSet is null)
        {
            throw new InvalidOperationException(
                $"Removing an explicit table '{MySqlAnnotationNames.CharSet}' requires an explicit target value.");
        }

        if (collationChanged && targetCollation is null)
        {
            throw new InvalidOperationException(
                $"Removing an explicit table '{RelationalAnnotationNames.Collation}' requires an explicit target value.");
        }

        if (storageEngineChanged && targetStorageEngine is null)
        {
            throw new InvalidOperationException(
                $"Removing an explicit table '{MySqlAnnotationNames.StorageEngine}' requires an explicit target value.");
        }

        builder
            .Append("ALTER TABLE ")
            .Append(DelimitMigrationIdentifier(operation.Name, operation.Schema));

        if (charSetChanged)
        {
            builder
                .Append(" DEFAULT CHARACTER SET = ")
                .Append(targetCharSet!);
        }

        if (appendCollation)
        {
            builder
                .Append(" DEFAULT COLLATE = ")
                .Append(targetCollation!);
        }

        if (storageEngineChanged)
        {
            builder
                .Append(" ENGINE = ")
                .Append(targetStorageEngine!);
        }

        builder.AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);
        EndStatement(builder);
    }

    private void AppendTableOptions(
        CreateTableOperation operation,
        MigrationCommandListBuilder builder
    )
    {
        var charSet = GetValidatedOptionalIdentifierAnnotation(operation, MySqlAnnotationNames.CharSet);
        var collation = GetValidatedTableCollation(operation);
        var storageEngine = GetValidatedOptionalIdentifierAnnotation(
            operation,
            MySqlAnnotationNames.StorageEngine);

        var comment = operation.Comment;

        ValidateCharacterSetAndCollation(charSet, collation);

        if (charSet is not null)
        {
            builder
                .Append(" CHARACTER SET ")
                .Append(charSet);
        }

        if (collation is not null)
        {
            builder
                .Append(" COLLATE ")
                .Append(collation);
        }

        if (storageEngine is not null)
        {
            builder
                .Append(" ENGINE = ")
                .Append(storageEngine);
        }

        if (!string.IsNullOrWhiteSpace(comment))
        {
            builder
                .Append(" COMMENT = ")
                .Append(MySqlSqlLiteralGenerator.GenerateDdlComment(comment));
        }
    }

    private static string? GetValidatedDatabaseCollation(
        AlterDatabaseOperation operation
    )
    {
        if (operation.FindAnnotation(MySqlAnnotationNames.Collation) is not null)
        {
            throw new InvalidOperationException(
                $"Database collation must use '{nameof(AlterDatabaseOperation.Collation)}' rather than "
                + $"the table-level '{MySqlAnnotationNames.Collation}' annotation.");
        }

        return ValidateOptionalIdentifier(operation.Collation, RelationalAnnotationNames.Collation);
    }

    private static string? GetValidatedTableCollation(
        IReadOnlyAnnotatable annotatable
    )
    {
        var relationalCollation = GetValidatedOptionalIdentifierAnnotation(
            annotatable,
            RelationalAnnotationNames.Collation);

        var providerCollation = GetValidatedOptionalIdentifierAnnotation(
            annotatable,
            MySqlAnnotationNames.Collation);

        if (relationalCollation is not null
            && providerCollation is not null
            && !string.Equals(relationalCollation, providerCollation, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Table collation metadata conflicts between '{RelationalAnnotationNames.Collation}' and "
                + $"'{MySqlAnnotationNames.Collation}'.");
        }

        return relationalCollation ?? providerCollation;
    }

    private static string? GetValidatedOptionalIdentifierAnnotation(
        IReadOnlyAnnotatable annotatable,
        string annotationName
    )
    {
        var annotation = annotatable.FindAnnotation(annotationName);
        if (annotation is null)
        {
            return null;
        }

        if (annotation.Value is not string value)
        {
            throw new InvalidOperationException(
                $"The '{annotationName}' annotation must contain a non-empty string.");
        }

        return ValidateOptionalIdentifier(value, annotationName);
    }

    private static string? ValidateOptionalIdentifier(
        string? value,
        string metadataName
    ) => value is null
        ? null
        : MySqlSqlTokenValidator.ValidateIdentifier(value, metadataName);

    private void ValidateCharacterSetAndCollation(
        string? charSet,
        string? collation
    )
    {
        if (charSet is null
            || collation is null)
        {
            return;
        }

        // WHY: Options and DDL must accept the same qualified charset aliases and shared collations.
        if (MySqlTextDefaults.IsCompatible(charSet, collation, Profile))
        {
            return;
        }

        throw new InvalidOperationException(
            $"The configured '{MySqlAnnotationNames.CharSet}' and '{RelationalAnnotationNames.Collation}' "
            + "values do not identify the same MySQL character set.");
    }
}
