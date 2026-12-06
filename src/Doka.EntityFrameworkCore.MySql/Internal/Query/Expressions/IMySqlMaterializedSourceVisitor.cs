namespace Doka.EntityFrameworkCore.MySql;

/// <summary>Allows an EF visitor to preserve the schema of a statement-owned definition.</summary>
internal interface IMySqlMaterializedSourceVisitor
{
    /// <summary>Visits the complete schema without pruning values needed by other references.</summary>
    SelectExpression VisitMaterializedSource(
        SelectExpression source
    );
}
