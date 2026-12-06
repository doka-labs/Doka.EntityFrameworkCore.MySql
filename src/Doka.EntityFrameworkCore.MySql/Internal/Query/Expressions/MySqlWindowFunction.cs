namespace Doka.EntityFrameworkCore.MySql;

/// <summary>Enumerates supported scalar calculations rather than accepting SQL function strings.</summary>
internal enum MySqlWindowFunction
{
    Count,
    LongCount,
    Sum,
    Average,
    Min,
    Max,
    RowNumber,
    Rank,
    DenseRank,
    Ntile,
    PercentRank,
    CumeDist,
    Lag,
    Lead,
    FirstValue,
    LastValue,
    NthValue,
}
