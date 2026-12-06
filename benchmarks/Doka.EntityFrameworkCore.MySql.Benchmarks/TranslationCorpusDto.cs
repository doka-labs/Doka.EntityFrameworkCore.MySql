namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

public sealed record TranslationCorpusDto(
    string CorpusVersion,
    IReadOnlyList<TranslationScenarioDto> Queries
);
