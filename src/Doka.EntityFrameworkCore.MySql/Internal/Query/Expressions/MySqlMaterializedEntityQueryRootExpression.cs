namespace Doka.EntityFrameworkCore.MySql;

/// <summary>Retains the mapped navigation identity of a completed entity source.</summary>
internal sealed class MySqlMaterializedEntityQueryRootExpression : EntityQueryRootExpression,
    IMySqlMaterializedQueryRoot
{
    /// <summary>Retains the detached origin and lexical identity of a mapped source.</summary>
    public MySqlMaterializedEntityQueryRootExpression(
        EntityQueryRootExpression sourceOrigin,
        int bindingId,
        MySqlSourceBindingKind kind = MySqlSourceBindingKind.Materialized,
        bool isRecursiveFrontier = false
    ) : this(
        sourceOrigin,
        bindingId,
        kind,
        isRecursiveFrontier,
        sourceOrigin.QueryProvider is null
            ? sourceOrigin
            : (EntityQueryRootExpression)sourceOrigin.DetachQueryProvider()) { }

    /// <summary>Initializes mapped-root metadata after the source provider has been detached.</summary>
    private MySqlMaterializedEntityQueryRootExpression(
        EntityQueryRootExpression sourceOrigin,
        int bindingId,
        MySqlSourceBindingKind kind,
        bool isRecursiveFrontier,
        EntityQueryRootExpression detachedSourceOrigin
    ) : base(sourceOrigin.EntityType)
    {
        // WHY: Constructor chaining preserves detachment before EF reads the original
        // entity metadata, matching the former primary-constructor initializer order.
        SourceOrigin = detachedSourceOrigin;
        BindingId = bindingId;
        Kind = kind;
        IsRecursiveFrontier = isRecursiveFrontier;
    }

    /// <summary>Gets the detached mapped root semantics retained by this lexical source.</summary>
    public EntityQueryRootExpression SourceOrigin { get; }

    /// <summary>Gets the compilation-local identity of the completed source.</summary>
    public int BindingId { get; }

    /// <inheritdoc />
    public MySqlSourceBindingKind Kind { get; }

    /// <inheritdoc />
    public bool IsRecursiveFrontier { get; }

    /// <inheritdoc />
    public override Expression DetachQueryProvider()
        => new MySqlMaterializedEntityQueryRootExpression(SourceOrigin, BindingId, Kind, IsRecursiveFrontier);

    /// <inheritdoc />
    public override EntityQueryRootExpression UpdateEntityType(
        IEntityType entityType
    ) => new MySqlMaterializedEntityQueryRootExpression(
        SourceOrigin.UpdateEntityType(entityType),
        BindingId,
        Kind,
        IsRecursiveFrontier);

    protected override void Print(
        ExpressionPrinter expressionPrinter
    ) => expressionPrinter
        .Append(
            Kind == MySqlSourceBindingKind.Ordinary
                ? "CommonTableEntityExpression("
                : "MaterializedEntitySource(")
        .Append(BindingId.ToString(CultureInfo.InvariantCulture))
        .Append(")");

    public override bool Equals(
        object? obj
    ) => obj is MySqlMaterializedEntityQueryRootExpression other
        && base.Equals(other)
        && BindingId == other.BindingId
        && Kind == other.Kind
        && IsRecursiveFrontier == other.IsRecursiveFrontier
        && SourceOrigin.Equals(other.SourceOrigin);

    public override int GetHashCode() => HashCode.Combine(
        base.GetHashCode(),
        BindingId,
        Kind,
        IsRecursiveFrontier,
        SourceOrigin);
}
