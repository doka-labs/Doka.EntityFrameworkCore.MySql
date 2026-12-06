namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// Creates the scoped source-binding query normalizer.
/// </summary>
internal sealed class MySqlQueryTranslationPreprocessorFactory : IQueryTranslationPreprocessorFactory
{
    private readonly QueryTranslationPreprocessorDependencies _dependencies;
    private readonly RelationalQueryTranslationPreprocessorDependencies _relationalDependencies;

    public MySqlQueryTranslationPreprocessorFactory(
        QueryTranslationPreprocessorDependencies dependencies,
        RelationalQueryTranslationPreprocessorDependencies relationalDependencies
    )
    {
        _dependencies = dependencies;
        _relationalDependencies = relationalDependencies;
    }

    /// <inheritdoc />
    public QueryTranslationPreprocessor Create(
        QueryCompilationContext queryCompilationContext
    ) => new MySqlQueryTranslationPreprocessor(_dependencies, _relationalDependencies, queryCompilationContext);
}
