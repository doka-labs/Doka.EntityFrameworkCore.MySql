namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// A MySQL JSON type mapping that preserves the statically known CLR type through the EF Core
/// pipeline instead of collapsing it to <see cref="string" />.
/// </summary>
/// <typeparam name="T">The JSON CLR type used in the EF model.</typeparam>
internal sealed class MySqlJsonTypeMapping<
    [DynamicallyAccessedMembers(
        DynamicallyAccessedMemberTypes.PublicMethods
        | DynamicallyAccessedMemberTypes.PublicProperties)]
    T>
    : RelationalTypeMapping<T>, IMySqlProviderOwnedModelTypeMapping
{
    public MySqlJsonTypeMapping(
        ValueConverter converter,
        ValueComparer comparer
    ) : base(
        new RelationalTypeMappingParameters(
            new CoreTypeMappingParameters(typeof(T), converter, comparer),
            "json",
            StoreTypePostfix.None,
            System.Data.DbType.String)) { }

    private MySqlJsonTypeMapping(
        RelationalTypeMappingParameters parameters
    ) : base(parameters) { }

    Type IMySqlProviderOwnedModelTypeMapping.ProviderClrType => Converter?.ProviderClrType
        ?? throw new InvalidOperationException("The JSON mapping does not expose its required value converter.");

    object IMySqlProviderOwnedModelTypeMapping.ConvertToModelValue(
        object providerValue
    ) => Converter?.ConvertFromProvider(providerValue)
        ?? throw new InvalidOperationException("The JSON mapping does not expose its required value converter.");

    /// <inheritdoc />
    protected override RelationalTypeMapping Clone(
        RelationalTypeMappingParameters parameters
    ) => new MySqlJsonTypeMapping<T>(parameters);

    /// <inheritdoc />
    public override Expression GenerateCodeLiteral(
        object value
    )
    {
        var json = GetJson(value);
        var jsonLiteral = Expression.Constant(json);
        var documentOptions = Expression.New(typeof(JsonDocumentOptions));

        if (typeof(T) == typeof(JsonElement))
        {
            return Expression.Call(
                MySqlJsonTypeMapping.JsonElementParseMethod,
                jsonLiteral,
                documentOptions);
        }

        if (typeof(T) == typeof(JsonDocument))
        {
            return Expression.Call(
                MySqlJsonTypeMapping.JsonDocumentParseMethod,
                jsonLiteral,
                documentOptions);
        }

        if (typeof(T) == typeof(JsonNode))
        {
            return Expression.Call(
                MySqlJsonTypeMapping.JsonNodeParseMethod,
                jsonLiteral,
                Expression.Constant(null, typeof(JsonNodeOptions?)),
                documentOptions);
        }

        if (typeof(T) == typeof(JsonObject)
            || typeof(T) == typeof(JsonArray))
        {
            return Expression.Convert(
                Expression.Call(
                    MySqlJsonTypeMapping.JsonNodeParseMethod,
                    jsonLiteral,
                    Expression.Constant(null, typeof(JsonNodeOptions?)),
                    documentOptions),
                typeof(T));
        }

        throw new InvalidOperationException(
            $"Cannot generate a JSON code literal for CLR type '{typeof(T).FullName}'.");
    }

    /// <inheritdoc />
    protected override string GenerateNonNullSqlLiteral(
        object value
    ) => MySqlSqlLiteralGenerator.Generate(GetJson(value));

    private static string GetJson(
        object value
    )
    {
        return value switch
        {
            JsonElement element => element.GetRawText(),
            JsonDocument document => document.RootElement.GetRawText(),
            JsonNode node => node.ToJsonString(),
            string s => s,
            _ => throw new InvalidOperationException(
                $"Cannot generate SQL literal for JSON value of type '{value.GetType().FullName}'."),
        };
    }
}
