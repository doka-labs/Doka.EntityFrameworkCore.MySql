namespace Doka.EntityFrameworkCore.MySql;

internal sealed class MySqlConnectionContractException : InvalidOperationException
{
    public MySqlConnectionContractException(
        MySqlConfigurationFailureReason reason,
        string message
    ) : base(message)
    {
        Reason = reason;
    }

    public MySqlConfigurationFailureReason Reason { get; }
}
