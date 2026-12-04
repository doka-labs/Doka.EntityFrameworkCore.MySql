namespace Doka.EntityFrameworkCore.MySql;

internal static partial class MySqlLoggerMessages
{
    private static readonly Action<ILogger, int, int, double, string, Exception?> s_retryAttempt =
        LoggerMessage.Define<int, int, double, string>(
            LogLevel.Warning,
            MySqlEventId.RetryAttempt,
            "Retrying transient MySQL operation. Attempt={Attempt} "
            + "MaxRetryCount={MaxRetryCount} DelayMs={DelayMs} "
            + "ExceptionType={ExceptionType}");

    private static readonly Action<ILogger, int, int, string, Exception?> s_retryLimitExceeded =
        LoggerMessage.Define<int, int, string>(
            LogLevel.Error,
            MySqlEventId.RetryLimitExceeded,
            "MySQL retry budget exhausted. Attempts={Attempts} "
            + "MaxRetryCount={MaxRetryCount} ExceptionType={ExceptionType}");

    private static readonly Action<ILogger, string, int, string, Exception?> s_softCancellation =
        LoggerMessage.Define<string, int, string>(
            LogLevel.Information,
            MySqlEventId.SoftCancellation,
            "MySQL command cancellation completed through the soft-cancel path. "
            + "ExecuteMethod={ExecuteMethod} CommandTimeout={CommandTimeout} "
            + "ConnectionState={ConnectionState}");

    private static readonly Action<ILogger, string, int, string, Exception?> s_hardCancellation =
        LoggerMessage.Define<string, int, string>(
            LogLevel.Warning,
            MySqlEventId.HardCancellation,
            "MySQL command cancellation escalated to the hard-cancel path. "
            + "ExecuteMethod={ExecuteMethod} CommandTimeout={CommandTimeout} "
            + "ConnectionState={ConnectionState}");

    private static readonly Action<ILogger, string, int, string, string, Exception?> s_commandTimeoutExhausted =
        LoggerMessage.Define<string, int, string, string>(
            LogLevel.Warning,
            MySqlEventId.CommandTimeoutExhausted,
            "MySQL command timeout exhausted. ExecuteMethod={ExecuteMethod} "
            + "CommandTimeout={CommandTimeout} ConnectionState={ConnectionState} "
            + "ExceptionType={ExceptionType}");

    private static readonly Action<ILogger, Guid, string, string, string, Exception?> s_commitUnknown =
        LoggerMessage.Define<Guid, string, string, string>(
            LogLevel.Warning,
            MySqlEventId.CommitUnknown,
            "MySQL transaction commit failed with an unknown outcome. "
            + "TransactionId={TransactionId} ConnectionState={ConnectionState} "
            + "ExceptionType={ExceptionType} Guidance={Guidance}");

    public static void RetryAttempt(
        ILogger logger,
        int attempt,
        int maxRetryCount,
        TimeSpan? delay,
        Exception exception
    )
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(exception);

        s_retryAttempt(
            logger,
            attempt,
            maxRetryCount,
            delay?.TotalMilliseconds ?? 0,
            exception.GetType()
                .Name,
            null);
    }

    public static void RetryLimitExceeded(
        ILogger logger,
        int attempts,
        int maxRetryCount,
        Exception exception
    )
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(exception);

        s_retryLimitExceeded(
            logger,
            attempts,
            maxRetryCount,
            exception.GetType()
                .Name,
            null);
    }

    public static void SoftCancellation(
        ILogger logger,
        string executeMethod,
        int commandTimeout,
        string connectionState
    )
    {
        ArgumentNullException.ThrowIfNull(logger);

        s_softCancellation(logger, executeMethod, commandTimeout, connectionState, null);
    }

    public static void HardCancellation(
        ILogger logger,
        string executeMethod,
        int commandTimeout,
        string connectionState
    )
    {
        ArgumentNullException.ThrowIfNull(logger);

        s_hardCancellation(logger, executeMethod, commandTimeout, connectionState, null);
    }

    public static void CommandTimeoutExhausted(
        ILogger logger,
        string executeMethod,
        int commandTimeout,
        string connectionState,
        Exception exception
    )
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(exception);

        s_commandTimeoutExhausted(
            logger,
            executeMethod,
            commandTimeout,
            connectionState,
            exception.GetType()
                .Name,
            null);
    }

    public static void CommitUnknown(
        ILogger logger,
        Guid transactionId,
        string connectionState,
        Exception exception
    )
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(exception);

        s_commitUnknown(
            logger,
            transactionId,
            connectionState,
            exception.GetType()
                .Name,
            "Use Database.CreateExecutionStrategy().ExecuteInTransaction(...) or "
            + "ExecuteInTransactionAsync(..., verifySucceeded: ...) to verify whether "
            + "the commit succeeded.",
            null);
    }
}
