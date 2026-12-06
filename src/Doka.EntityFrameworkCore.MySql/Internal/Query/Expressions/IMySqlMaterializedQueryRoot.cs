namespace Doka.EntityFrameworkCore.MySql;

/// <summary>Identifies a lexical source without embedding its dependency graph.</summary>
internal interface IMySqlMaterializedQueryRoot
{
    /// <summary>Gets the lexical definition identity within one query compilation.</summary>
    int BindingId { get; }

    /// <summary>Gets the evaluation contract owned by the lexical definition.</summary>
    MySqlSourceBindingKind Kind { get; }

    /// <summary>Gets whether this leaf denotes the previous recursive iteration instead of the completed relation.</summary>
    bool IsRecursiveFrontier { get; }
}
