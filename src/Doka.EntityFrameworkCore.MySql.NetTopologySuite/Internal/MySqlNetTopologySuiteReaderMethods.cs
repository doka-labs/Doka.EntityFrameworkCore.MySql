using System.Data.Common;

namespace Doka.EntityFrameworkCore.MySql;

/// <summary>Holds the data reader methods the geometry mappings bind to, once for every geometry type.</summary>
internal static class MySqlNetTopologySuiteReaderMethods
{
    internal static readonly MethodInfo GetValue = typeof(DbDataReader).GetMethod(
        nameof(DbDataReader.GetValue),
        [typeof(int)])!;
}
