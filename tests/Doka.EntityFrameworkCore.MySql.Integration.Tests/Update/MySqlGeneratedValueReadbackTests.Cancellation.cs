using System.Collections;

namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlGeneratedValueReadbackTests
{
    /// <summary>Cancels an in-flight readback after one row was propagated and rolls back the whole group.</summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public async Task InFlightReadbackCancellationDiscardsPartialGeneratedValues()
    {
        // Arrange
        using var cancellation = new CancellationTokenSource();
        CancellableReadbackReader? observedReader = null;
        var secondReadStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var capture = new ReadbackCapture
        {
            AfterExecution = (command, reader, _) =>
            {
                if (command.CommandText.Contains("UNION ALL", StringComparison.Ordinal))
                {
                    observedReader = new CancellableReadbackReader(reader, secondReadStarted);

                    return ValueTask.FromResult<DbDataReader>(observedReader);
                }

                return ValueTask.FromResult(reader);
            },
        };

        await using var context = CreateContext<int, StandardMode>(IntegrationDatabaseTarget.MySql84, capture);
        await RecreateTableAsync(context, CancellationToken.None);
        var rows = CreateIntegerRows(8);
        AddRows(context, rows);
        capture.Enabled = true;

        bool firstRowConsumed;
        bool saveWasPending;

        // Act
        var save = context.SaveChangesAsync(cancellation.Token);

        try
        {
            // WHY: Cancellation is the operation under test after this boundary; the wait only bounds a stalled test.
            await secondReadStarted.Task.WaitAsync(TimeSpan.FromSeconds(15), CancellationToken.None);

            // WHY: The provider propagates the first result before requesting
            // the second. EF may defer writing the generated value back to the
            // entity until SaveChanges finishes, so observe the reader boundary.
            firstRowConsumed = observedReader?.CompletedReads >= 1;
            saveWasPending = !save.IsCompleted;
        }
        finally
        {
            await cancellation.CancelAsync();
        }

        var exception = await Record.ExceptionAsync(() => save);

        capture.Enabled = false;
        var persistedCount = await context
            .Rows
            .AsNoTracking()
            .CountAsync(CancellationToken.None);

        // Assert
        Assert.True(firstRowConsumed);
        Assert.True(saveWasPending);
        Assert.IsAssignableFrom<OperationCanceledException>(exception);
        Assert.NotNull(observedReader);
        Assert.True(observedReader.PendingReadObserved);
        Assert.True(observedReader.CompletedReads >= 1);
        Assert.Equal(0, persistedCount);
        Assert.All(rows, row => Assert.Equal(0, row.Stamp));
        Assert.All(
            rows,
            row => Assert.Equal(
                EntityState.Added,
                context.Entry(row)
                    .State));
    }

    /// <summary>Delegates real rows to the connector and holds the second read until cancellation.</summary>
    private sealed class CancellableReadbackReader : DbDataReader
    {
        private readonly DbDataReader _inner;
        private readonly TaskCompletionSource<bool> _secondReadStarted;

        private bool _disposed;
        private int _readAttempts;

        public CancellableReadbackReader(
            DbDataReader inner,
            TaskCompletionSource<bool> secondReadStarted
        )
        {
            _inner = inner;
            _secondReadStarted = secondReadStarted;
        }

        internal int CompletedReads { get; private set; }
        internal bool PendingReadObserved { get; private set; }

        public override object this[
            int ordinal
        ] => _inner[ordinal];

        public override object this[
            string name
        ] => _inner[name];

        public override int Depth => _inner.Depth;
        public override int FieldCount => _inner.FieldCount;
        public override int VisibleFieldCount => _inner.VisibleFieldCount;
        public override bool HasRows => _inner.HasRows;
        public override bool IsClosed => _inner.IsClosed;
        public override int RecordsAffected => _inner.RecordsAffected;

        public override void Close()
        {
            if (!_disposed)
            {
                _inner.Close();
            }
        }

        public override DataTable? GetSchemaTable() => _inner.GetSchemaTable();

        public override bool GetBoolean(
            int ordinal
        ) => _inner.GetBoolean(ordinal);

        public override byte GetByte(
            int ordinal
        ) => _inner.GetByte(ordinal);

        public override long GetBytes(
            int ordinal,
            long offset,
            byte[]? buffer,
            int bufferOffset,
            int length
        ) => _inner.GetBytes(ordinal, offset, buffer, bufferOffset, length);

        public override char GetChar(
            int ordinal
        ) => _inner.GetChar(ordinal);

        public override long GetChars(
            int ordinal,
            long offset,
            char[]? buffer,
            int bufferOffset,
            int length
        ) => _inner.GetChars(ordinal, offset, buffer, bufferOffset, length);

        public override string GetDataTypeName(
            int ordinal
        ) => _inner.GetDataTypeName(ordinal);

        public override DateTime GetDateTime(
            int ordinal
        ) => _inner.GetDateTime(ordinal);

        public override decimal GetDecimal(
            int ordinal
        ) => _inner.GetDecimal(ordinal);

        public override double GetDouble(
            int ordinal
        ) => _inner.GetDouble(ordinal);

        public override Type GetFieldType(
            int ordinal
        ) => _inner.GetFieldType(ordinal);

        public override float GetFloat(
            int ordinal
        ) => _inner.GetFloat(ordinal);

        public override Guid GetGuid(
            int ordinal
        ) => _inner.GetGuid(ordinal);

        public override short GetInt16(
            int ordinal
        ) => _inner.GetInt16(ordinal);

        public override int GetInt32(
            int ordinal
        ) => _inner.GetInt32(ordinal);

        public override long GetInt64(
            int ordinal
        ) => _inner.GetInt64(ordinal);

        public override string GetName(
            int ordinal
        ) => _inner.GetName(ordinal);

        public override int GetOrdinal(
            string name
        ) => _inner.GetOrdinal(name);

        public override string GetString(
            int ordinal
        ) => _inner.GetString(ordinal);

        public override object GetValue(
            int ordinal
        ) => _inner.GetValue(ordinal);

        public override int GetValues(
            object[] values
        ) => _inner.GetValues(values);

        public override bool IsDBNull(
            int ordinal
        ) => _inner.IsDBNull(ordinal);

        public override bool NextResult() => _inner.NextResult();
        public override bool Read() => _inner.Read();
        public override IEnumerator GetEnumerator() => ((IEnumerable)_inner).GetEnumerator();

        public override T GetFieldValue<T>(
            int ordinal
        ) => _inner.GetFieldValue<T>(ordinal);

        public override Task<T> GetFieldValueAsync<T>(
            int ordinal,
            CancellationToken cancellationToken
        ) => _inner.GetFieldValueAsync<T>(ordinal, cancellationToken);

        public override Task<bool> IsDBNullAsync(
            int ordinal,
            CancellationToken cancellationToken
        ) => _inner.IsDBNullAsync(ordinal, cancellationToken);

        public override Task<bool> NextResultAsync(
            CancellationToken cancellationToken
        ) => _inner.NextResultAsync(cancellationToken);

        public override async Task<bool> ReadAsync(
            CancellationToken cancellationToken
        )
        {
            if (++_readAttempts == 2)
            {
                PendingReadObserved = true;
                _secondReadStarted.TrySetResult(true);
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            }

            var read = await _inner.ReadAsync(cancellationToken);

            if (read)
            {
                CompletedReads++;
            }

            return read;
        }

        protected override void Dispose(
            bool disposing
        )
        {
            if (disposing && !_disposed)
            {
                _disposed = true;
                _inner.Dispose();
            }

            base.Dispose(disposing);
        }

        public override async ValueTask DisposeAsync()
        {
            try
            {
                if (!_disposed)
                {
                    _disposed = true;
                    await _inner.DisposeAsync();
                }
            }
            finally
            {
                // WHY: Base disposal still runs when the connector cleanup throws.
                await base.DisposeAsync();
            }
        }
    }
}
