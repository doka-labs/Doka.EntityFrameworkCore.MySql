namespace Doka.EntityFrameworkCore.MySql;

internal enum MySqlMigrationOperationResultKind : byte
{
    Generated = 1,
    Consumed = 2,
}
