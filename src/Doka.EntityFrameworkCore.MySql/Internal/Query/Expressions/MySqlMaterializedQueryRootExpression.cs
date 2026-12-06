namespace Doka.EntityFrameworkCore.MySql;

/// <summary>Carries a flat projection reference through ordinary EF navigation processing.</summary>
internal sealed class MySqlMaterializedQueryRootExpression : QueryRootExpression, IMySqlMaterializedQueryRoot
{
    /// <summary>Retains the element type and lexical identity of a flat source.</summary>
    public MySqlMaterializedQueryRootExpression(
        Type elementType,
        int bindingId,
        MySqlSourceBindingKind kind = MySqlSourceBindingKind.Materialized,
        bool isRecursiveFrontier = false
    ) : base(elementType)
    {
        BindingId = bindingId;
        Kind = kind;
        IsRecursiveFrontier = isRecursiveFrontier;
    }

    /// <inheritdoc />
    public int BindingId { get; }

    /// <inheritdoc />
    public MySqlSourceBindingKind Kind { get; }

    /// <inheritdoc />
    public bool IsRecursiveFrontier { get; }

    /// <inheritdoc />
    public override Expression DetachQueryProvider()
        => new MySqlMaterializedQueryRootExpression(ElementType, BindingId, Kind, IsRecursiveFrontier);

    protected override void Print(
        ExpressionPrinter expressionPrinter
    ) => expressionPrinter
        .Append(
            Kind == MySqlSourceBindingKind.Ordinary
                ? "CommonTableExpression("
                : "MaterializedSource(")
        .Append(BindingId.ToString(CultureInfo.InvariantCulture))
        .Append(")");

    public override bool Equals(
        object? obj
    ) => obj is MySqlMaterializedQueryRootExpression other
        && base.Equals(other)
        && BindingId == other.BindingId
        && Kind == other.Kind
        && IsRecursiveFrontier == other.IsRecursiveFrontier;

    public override int GetHashCode() => HashCode.Combine(base.GetHashCode(), BindingId, Kind, IsRecursiveFrontier);
}
