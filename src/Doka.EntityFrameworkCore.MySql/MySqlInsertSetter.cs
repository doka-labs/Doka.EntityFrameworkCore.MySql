namespace Doka.EntityFrameworkCore.MySql;

/// <summary>Pairs actual mapped property identity with its unevaluated source-value expression.</summary>
internal readonly record struct MySqlInsertSetter(
    IProperty Property,
    LambdaExpression ValueSelector,
    MethodInfo ProjectionMethod
);
