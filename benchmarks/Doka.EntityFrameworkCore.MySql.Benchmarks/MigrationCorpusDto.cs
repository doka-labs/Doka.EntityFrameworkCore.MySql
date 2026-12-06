namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

public sealed record MigrationCorpusDto(
    string CorpusVersion,
    IReadOnlyList<MigrationScenarioDto> Diffs
);
