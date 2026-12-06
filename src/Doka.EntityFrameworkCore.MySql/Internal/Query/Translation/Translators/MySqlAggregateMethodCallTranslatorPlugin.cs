namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// MySQL-specific aggregate method call translator plugin.
/// Translates <c>string.Join(separator, group)</c> to <c>GROUP_CONCAT(expr SEPARATOR separator)</c>.
/// </summary>
internal sealed class MySqlAggregateMethodCallTranslatorPlugin : IAggregateMethodCallTranslatorPlugin
{
    public MySqlAggregateMethodCallTranslatorPlugin(
        ISqlExpressionFactory sqlExpressionFactory
    )
    {
        Translators = new IAggregateMethodCallTranslator[]
        {
            new MySqlStringAggregateTranslator(sqlExpressionFactory),
        };
    }

    public IEnumerable<IAggregateMethodCallTranslator> Translators { get; }
}
