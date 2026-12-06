namespace Doka.EntityFrameworkCore.MySql;

internal static partial class MySqlLoggerMessages
{
    private static readonly Action<ILogger, string, string, Exception?> s_lockReleaseFailed =
        LoggerMessage.Define<string, string>(
            LogLevel.Warning,
            MySqlEventId.LockReleaseFailed,
            "MySQL migration advisory lock release failed. "
            + "LockScopeId={LockScopeId} ExceptionType={ExceptionType}. "
            + "The dedicated connection is still disposed, which releases the session-scoped lock implicitly.");

    private static readonly Action<ILogger, string, double, Exception?> s_migrationLockAcquired =
        LoggerMessage.Define<string, double>(
            LogLevel.Information,
            MySqlEventId.MigrationLockAcquired,
            "MySQL migration advisory lock acquired. LockScopeId={LockScopeId} DurationMs={DurationMs}");

    private static readonly Action<ILogger, string, double, string, Exception?> s_migrationLockTimeout =
        LoggerMessage.Define<string, double, string>(
            LogLevel.Warning,
            MySqlEventId.MigrationLockTimeout,
            "MySQL migration advisory lock timed out. "
            + "LockScopeId={LockScopeId} DurationMs={DurationMs} ExceptionType={ExceptionType}");

    private static readonly Action<ILogger, string, double, string, Exception?> s_migrationLockAcquireFailed =
        LoggerMessage.Define<string, double, string>(
            LogLevel.Error,
            MySqlEventId.MigrationLockAcquireFailed,
            "MySQL migration advisory lock acquisition failed. "
            + "LockScopeId={LockScopeId} DurationMs={DurationMs} ExceptionType={ExceptionType}");

    private static readonly Action<ILogger, string, string, string, int, Exception?>
        s_migrationOperationHandlerSelected = LoggerMessage.Define<string, string, string, int>(
            LogLevel.Information,
            MySqlEventId.MigrationOperationHandlerSelected,
            "Selected custom migration-operation handler. HandlerId={HandlerId} "
            + "OperationType={OperationType} GenerationMode={GenerationMode} "
            + "OperationOrdinal={OperationOrdinal}");

    private static readonly Action<ILogger, MySqlMigrationHandlerFailureCode, string, string, Exception?>
        s_invalidMigrationOperationHandlerRegistration =
            LoggerMessage.Define<MySqlMigrationHandlerFailureCode, string, string>(
                LogLevel.Error,
                MySqlEventId.InvalidMigrationOperationHandlerRegistration,
                "Custom migration-operation handler registration is invalid. "
                + "FailureCode={FailureCode} HandlerId={HandlerId} OperationType={OperationType}");

    private static readonly Action<
        ILogger,
        string,
        string,
        string,
        int,
        MySqlMigrationHandlerFailureCode,
        string,
        Exception?> s_migrationOperationHandlerFailed =
        LoggerMessage.Define<string, string, string, int, MySqlMigrationHandlerFailureCode, string>(
            LogLevel.Error,
            MySqlEventId.MigrationOperationHandlerFailed,
            "Custom migration-operation handler failed. HandlerId={HandlerId} "
            + "OperationType={OperationType} GenerationMode={GenerationMode} "
            + "OperationOrdinal={OperationOrdinal} FailureCode={FailureCode} "
            + "ExceptionType={ExceptionType}");

    private static readonly Action<ILogger, string, string, string, int, MySqlMigrationHandlerFailureCode, Exception?>
        s_migrationOperationHandlerContractViolation =
            LoggerMessage.Define<string, string, string, int, MySqlMigrationHandlerFailureCode>(
                LogLevel.Error,
                MySqlEventId.MigrationOperationHandlerContractViolation,
                "Custom migration-operation handler violated its invocation contract. "
                + "HandlerId={HandlerId} OperationType={OperationType} "
                + "GenerationMode={GenerationMode} OperationOrdinal={OperationOrdinal} "
                + "FailureCode={FailureCode}");

    private static readonly Action<ILogger, string, string, int, Exception?> s_unknownMigrationOperation =
        LoggerMessage.Define<string, string, int>(
            LogLevel.Error,
            MySqlEventId.UnknownMigrationOperation,
            "No built-in or custom migration-operation handler owns the operation. "
            + "OperationType={OperationType} GenerationMode={GenerationMode} "
            + "OperationOrdinal={OperationOrdinal}");

    public static void LockReleaseFailed(
        ILogger logger,
        string lockScopeId,
        Exception exception
    )
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(exception);

        s_lockReleaseFailed(
            logger,
            lockScopeId,
            exception.GetType()
                .Name,
            null);
    }

    public static void MigrationLockAcquired(
        ILogger logger,
        string lockScopeId,
        TimeSpan duration
    )
    {
        ArgumentNullException.ThrowIfNull(logger);

        s_migrationLockAcquired(logger, lockScopeId, duration.TotalMilliseconds, null);
    }

    public static void MigrationLockTimeout(
        ILogger logger,
        string lockScopeId,
        TimeSpan duration,
        Exception exception
    )
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(exception);

        s_migrationLockTimeout(
            logger,
            lockScopeId,
            duration.TotalMilliseconds,
            exception.GetType()
                .Name,
            null);
    }

    public static void MigrationLockAcquireFailed(
        ILogger logger,
        string lockScopeId,
        TimeSpan duration,
        Exception exception
    )
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(exception);

        s_migrationLockAcquireFailed(
            logger,
            lockScopeId,
            duration.TotalMilliseconds,
            exception.GetType()
                .Name,
            null);
    }

    public static void MigrationOperationHandlerSelected(
        ILogger logger,
        string handlerId,
        string operationType,
        string generationMode,
        int operationOrdinal
    )
    {
        ArgumentNullException.ThrowIfNull(logger);

        s_migrationOperationHandlerSelected(
            logger,
            handlerId,
            operationType,
            generationMode,
            operationOrdinal,
            null);
    }

    public static void InvalidMigrationOperationHandlerRegistration(
        ILogger logger,
        MySqlMigrationOperationHandlerException exception
    )
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(exception);

        s_invalidMigrationOperationHandlerRegistration(
            logger,
            exception.FailureCode,
            exception.HandlerId ?? "unknown",
            exception.OperationType,
            null);
    }

    public static void MigrationOperationHandlerFailed(
        ILogger logger,
        string handlerId,
        string operationType,
        string generationMode,
        int operationOrdinal,
        MySqlMigrationHandlerFailureCode failureCode,
        Exception exception
    )
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(exception);

        s_migrationOperationHandlerFailed(
            logger,
            handlerId,
            operationType,
            generationMode,
            operationOrdinal,
            failureCode,
            exception.GetType()
                .FullName
            ?? exception.GetType()
                .Name,
            null);
    }

    public static void MigrationOperationHandlerContractViolation(
        ILogger logger,
        string handlerId,
        string operationType,
        string generationMode,
        int operationOrdinal,
        MySqlMigrationHandlerFailureCode failureCode
    )
    {
        ArgumentNullException.ThrowIfNull(logger);

        s_migrationOperationHandlerContractViolation(
            logger,
            handlerId,
            operationType,
            generationMode,
            operationOrdinal,
            failureCode,
            null);
    }

    public static void UnknownMigrationOperation(
        ILogger logger,
        string operationType,
        string generationMode,
        int operationOrdinal
    )
    {
        ArgumentNullException.ThrowIfNull(logger);

        s_unknownMigrationOperation(logger, operationType, generationMode, operationOrdinal, null);
    }
}
