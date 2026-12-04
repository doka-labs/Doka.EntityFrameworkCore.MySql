namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlQuerySqlGenerator
{
    private void EmitShift(
        SqlFunctionExpression expression,
        bool isRightShift
    )
    {
        var arguments = GetRequiredArguments(expression, 2);
        var resultType = expression.Type.UnwrapNullableType();
        var bitWidth = resultType == typeof(long) || resultType == typeof(ulong)
            ? 64
            : 32;

        if (isRightShift)
        {
            if (resultType == typeof(uint)
                || resultType == typeof(ulong))
            {
                EmitUnsignedRightShift(arguments[0], arguments[1], bitWidth);
            }
            else
            {
                EmitSignedRightShift(arguments[0], arguments[1], bitWidth);
            }

            return;
        }

        if (resultType == typeof(uint))
        {
            Sql.Append("((");
            Visit(arguments[0]);
            Sql.Append(" << ");
            EmitMaskedShift(arguments[1], bitWidth);
            Sql.Append(") & 4294967295)");
            return;
        }

        if (resultType == typeof(ulong))
        {
            Sql.Append("(");
            Visit(arguments[0]);
            Sql.Append(" << ");
            EmitMaskedShift(arguments[1], bitWidth);
            Sql.Append(")");
            return;
        }

        if (bitWidth == 32)
        {
            EmitSignedInt32LeftShift(arguments[0], arguments[1]);
            return;
        }

        Sql.Append("CAST((CAST(");
        Visit(arguments[0]);
        Sql.Append(" AS SIGNED) << ");
        EmitMaskedShift(arguments[1], bitWidth);
        Sql.Append(") AS SIGNED)");
    }

    /// <summary>
    /// Preserves CLR arithmetic right-shift semantics for negative values while
    /// applying the CLR shift-count mask. MySQL-family bitwise operators otherwise
    /// interpret the operand as unsigned and zero-fill the high bits.
    /// </summary>
    private void EmitSignedRightShift(
        SqlExpression value,
        SqlExpression shift,
        int bitWidth
    )
    {
        Sql.Append("(CASE WHEN ");
        Visit(value);
        Sql.Append(" < 0 THEN CAST((~((~");
        Visit(value);
        Sql.Append(") >> ");
        EmitMaskedShift(shift, bitWidth);
        Sql.Append(")) AS SIGNED) ELSE CAST((");
        Visit(value);
        Sql.Append(" >> ");
        EmitMaskedShift(shift, bitWidth);
        Sql.Append(") AS SIGNED) END)");
    }

    private void EmitUnsignedRightShift(
        SqlExpression value,
        SqlExpression shift,
        int bitWidth
    )
    {
        Sql.Append("(");

        if (bitWidth == 32)
        {
            Sql.Append("(");
            Visit(value);
            Sql.Append(" & 4294967295)");
        }
        else
        {
            Visit(value);
        }

        Sql.Append(" >> ");
        EmitMaskedShift(shift, bitWidth);
        Sql.Append(")");
    }

    /// <summary>
    /// Narrows the engine's unsigned 64-bit shift result back to the signed
    /// 32-bit domain required by CLR integer promotion.
    /// </summary>
    private void EmitSignedInt32LeftShift(
        SqlExpression value,
        SqlExpression shift
    )
    {
        Sql.Append("CAST((CAST((((CAST(");
        Visit(value);
        Sql.Append(" AS SIGNED) << ");
        EmitMaskedShift(shift, 32);
        Sql.Append(") & 4294967295) ^ 2147483648) AS SIGNED) - 2147483648) AS SIGNED)");
    }

    private void EmitMaskedShift(
        SqlExpression shift,
        int bitWidth
    )
    {
        Sql.Append("(");
        Visit(shift);
        Sql.Append(
            bitWidth == 64
                ? " & 63)"
                : " & 31)");
    }
}
