namespace Doka.EntityFrameworkCore.MySql;

/// <summary>Translates JSON collections, indexing, and their natural element ordering.</summary>
internal sealed partial class MySqlQueryableMethodTranslatingExpressionVisitor
{
    private const string MySqlValuesOrderingColumnName = "_ord";
    private const string MySqlValuesValueColumnName = "Value";

    private const string PrimitiveCollectionOrdinalityColumnName = "key";

    /// <summary>
    /// Collapses indexing into a naturally ordered <c>JSON_TABLE</c> rowset back
    /// into one <see cref="JsonScalarExpression" />. EF Core's ExecuteUpdate setter
    /// recognizer requires that scalar path form for updates such as
    /// <c>SetProperty(entity => entity.Values.ElementAt(1), value)</c>.
    /// </summary>
    protected override ShapedQueryExpression? TranslateElementAtOrDefault(
        ShapedQueryExpression source,
        Expression index,
        bool returnDefault
    )
    {
        if (returnDefault
            || TranslateExpression(index) is not { } translatedIndex
            || source.QueryExpression is not SelectExpression selectExpression
            || !TryGetElementProjection(source, selectExpression, out var projection, out var projectionColumn))
        {
            return base.TranslateElementAtOrDefault(source, index, returnDefault);
        }

        switch (selectExpression)
        {
            case
                {
                    Tables: [MySqlJsonTableExpression jsonTable],
                    Predicate: null,
                    GroupBy: [],
                    Having: null,
                    IsDistinct: false,
                    Orderings: [{ IsAscending: true, Expression: ColumnExpression orderingColumn }],
                    Limit: null,
                    Offset: null,
                }
                when orderingColumn.TableAlias == jsonTable.Alias
                && orderingColumn.Name == GetOrdinalityColumnName(jsonTable):
                return UpdateElementQuery(
                    source,
                    CreateJsonTableElement(jsonTable, translatedIndex, projection, projectionColumn.IsNullable));

            case
            {
                Tables:
                [
                    ValuesExpression
                    {
                        ColumnNames: [MySqlValuesOrderingColumnName, MySqlValuesValueColumnName],
                        ValuesParameter: { } parameter,
                    },
                ],
                Predicate: null,
                GroupBy: [],
                Having: null,
                IsDistinct: false,
                Orderings:
                [
                    { IsAscending: true, Expression: ColumnExpression { Name: MySqlValuesOrderingColumnName } },
                ],
                Limit: null,
                Offset: null,
            }:
                return UpdateElementQuery(
                    source,
                    CreateParameterElement(parameter, translatedIndex, projection, projectionColumn.IsNullable));

            case
            {
                Tables:
                [
                    ValuesExpression
                    {
                        ColumnNames: [MySqlValuesOrderingColumnName, MySqlValuesValueColumnName],
                        RowValues: { } rows,
                    },
                ],
                Predicate: null,
                GroupBy: [],
                Having: null,
                IsDistinct: false,
                Orderings:
                [
                    { IsAscending: true, Expression: ColumnExpression { Name: MySqlValuesOrderingColumnName } },
                ],
                Limit: null,
                Offset: null,
            }:
                {
                    var whenClauses = rows
                        .Select(row => new CaseWhenClause(
                            _sqlExpressionFactory.Equal(translatedIndex, row.Values[0]),
                            row.Values[1]))
                        .ToArray();

                    var fallback = _sqlExpressionFactory.Constant(null, projection.Type, projection.TypeMapping);

                    return UpdateElementQuery(source, _sqlExpressionFactory.Case(whenClauses, fallback));
                }
            default:
                return base.TranslateElementAtOrDefault(source, index, returnDefault);
        }
    }

    /// <summary>Addresses the element of a JSON_TABLE row source directly by its path.</summary>
    private static JsonScalarExpression CreateJsonTableElement(
        MySqlJsonTableExpression jsonTable,
        SqlExpression translatedIndex,
        SqlExpression projection,
        bool nullable
    )
    {
        var path = jsonTable.Path?.ToList() ?? [];
        var json = jsonTable.JsonExpression;

        if (json is JsonScalarExpression innerScalar)
        {
            json = innerScalar.Json;
            path.InsertRange(0, innerScalar.Path);
        }

        path.Add(new PathSegment(translatedIndex));

        return new JsonScalarExpression(
            json,
            path,
            projection.Type,
            projection.TypeMapping,
            nullable);
    }

    /// <summary>Addresses the element of a collection parameter in its JSON form.</summary>
    private JsonScalarExpression CreateParameterElement(
        SqlParameterExpression parameter,
        SqlExpression translatedIndex,
        SqlExpression projection,
        bool nullable
    )
    {
        var elementMapping = projection.TypeMapping ?? _typeMappingSource.FindMapping(projection.Type);
        var collectionMapping = parameter.TypeMapping
            ?? _typeMappingSource.FindMapping(
                parameter.Type,
                _queryCompilationContext.Model,
                elementMapping);

        var json = collectionMapping is null
            ? parameter
            : parameter.ApplyTypeMapping(collectionMapping);

        return new JsonScalarExpression(
            json,
            [new PathSegment(translatedIndex)],
            projection.Type,
            elementMapping,
            nullable);
    }

    private static bool TryGetElementProjection(
        ShapedQueryExpression source,
        SelectExpression selectExpression,
        [NotNullWhen(true)] out SqlExpression? projection,
        [NotNullWhen(true)] out ColumnExpression? projectionColumn
    )
    {
        var shaper = source.ShaperExpression;
        if (shaper is UnaryExpression { NodeType: ExpressionType.Convert } conversion
            && Nullable.GetUnderlyingType(conversion.Operand.Type) == conversion.Type)
        {
            shaper = conversion.Operand;
        }

        if (shaper is not ProjectionBindingExpression projectionBinding
            || selectExpression.GetProjection(projectionBinding) is not SqlExpression sqlProjection)
        {
            projection = null;
            projectionColumn = null;
            return false;
        }

        projectionColumn = sqlProjection switch
        {
            ColumnExpression column => column,
            SqlUnaryExpression { OperatorType: ExpressionType.Convert, Operand: ColumnExpression column } => column,
            _ => null,
        };

        projection = projectionColumn is null
            ? null
            : sqlProjection;

        return projection is not null;
    }

    private ShapedQueryExpression UpdateElementQuery(
        ShapedQueryExpression source,
        SqlExpression element
    )
    {
        // WHY: EF's JSON setter recognizer requires this provider-constructed internal scalar SelectExpression.
#pragma warning disable EF1001
        var scalarSelect = new SelectExpression(element, _queryCompilationContext.SqlAliasManager);
#pragma warning restore EF1001

        return source.UpdateQueryExpression(scalarSelect);
    }

    /// <summary>
    /// Tells EF Core's translator that a <see cref="SelectExpression" /> whose row source is a
    /// <see cref="MySqlJsonTableExpression" /> ordered by its synthetic <c>key</c> ordinality
    /// column is "naturally ordered" -- the ordering reflects the inherent row order JSON_TABLE
    /// produces (1, 2, 3, ...), not an explicit user OrderBy. Without this hook EF Core fires
    /// <c>DistinctAfterOrderByWithoutRowLimitingOperatorWarning</c> on every Distinct over a
    /// JSON_TABLE-derived collection because it cannot tell the ordering apart from a user
    /// `.OrderBy()` whose meaning would be lost across the Distinct. Mirrors the SqlServer
    /// <see href="https://github.com/dotnet/efcore/blob/release/10.0/src/EFCore.SqlServer/Query/Internal/SqlServerQueryableMethodTranslatingExpressionVisitor.cs">
    /// OPENJSON</see> recognition shape; differs only in not requiring a <c>Convert</c> wrapper
    /// around the key column (our key is already typed <see cref="int" />; SqlServer's OPENJSON
    /// key is string and gets converted to int for ordering).
    /// </summary>
    protected override bool IsNaturallyOrdered(
        SelectExpression selectExpression
    )
    {
        if (selectExpression.Tables is not [MySqlJsonTableExpression jsonTable, ..])
        {
            return false;
        }

        if (selectExpression.Orderings is not [{ IsAscending: true, Expression: ColumnExpression orderingColumn }])
        {
            return false;
        }

        return orderingColumn.TableAlias == jsonTable.Alias
            && orderingColumn.Name == GetOrdinalityColumnName(jsonTable);
    }

    /// <summary>Declares the value column, when its mapping is known, and the ordinality column of a primitive collection.</summary>
    private static List<MySqlJsonTableExpression.ColumnInfo> CreatePrimitiveCollectionColumns(
        RelationalTypeMapping? jsonTableValueMapping,
        RelationalTypeMapping keyTypeMapping
    )
    {
        var columns = new List<MySqlJsonTableExpression.ColumnInfo>(2);

        if (jsonTableValueMapping is not null)
        {
            columns.Add(
                new MySqlJsonTableExpression.ColumnInfo(
                    Name: "value",
                    TypeMapping: jsonTableValueMapping,
                    Path: [],
                    AsJson: false,
                    ForOrdinality: false));
        }

        // The ordinality column matches SqlServer OPENJSON's "key" column semantics. Type mapping
        // is integer because JSON_TABLE FOR ORDINALITY always returns BIGINT-shaped values.
        columns.Add(
            new MySqlJsonTableExpression.ColumnInfo(
                Name: PrimitiveCollectionOrdinalityColumnName,
                TypeMapping: keyTypeMapping,
                Path: null,
                AsJson: false,
                ForOrdinality: true));

        return columns;
    }

    /// <summary>
    /// Translates a SQL expression that holds a primitive collection (an <c>int[]</c> column,
    /// an inline array constant, etc.) into a JSON_TABLE call exposing two columns: <c>value</c>
    /// (the element value) and <c>key</c> (its 1-based ordinality position).
    /// </summary>
    protected override ShapedQueryExpression TranslatePrimitiveCollection(
        SqlExpression sqlExpression,
        IProperty? property,
        string tableAlias
    )
    {
        var elementTypeMapping = (RelationalTypeMapping?)sqlExpression.TypeMapping?.ElementTypeMapping;
        var sequenceType = TryGetSequenceType(sqlExpression.Type)
            ?? throw new InvalidOperationException(
                "Primitive-collection translation requires a sequence type; "
                + $"'{sqlExpression.Type}' is not enumerable.");

        var unwrapped = sequenceType.UnwrapNullableType();
        var jsonTableValueMapping = MySqlJsonTableValueEncoding.GetExtractionTypeMapping(
            unwrapped,
            elementTypeMapping,
            _typeMappingSource);

        var keyTypeMapping = _typeMappingSource.FindMapping(typeof(int))!;
        var columns = CreatePrimitiveCollectionColumns(jsonTableValueMapping, keyTypeMapping);

        var jsonTableExpression = new MySqlJsonTableExpression(
            alias: tableAlias,
            jsonExpression: sqlExpression,
            path: null,
            columnInfos: columns);

        var isNullable = property?.GetElementType()
                ?.IsNullable
            ?? IsNullableType(sequenceType);

        var valueColumn = new ColumnExpression(
            name: "value",
            tableAlias: tableAlias,
            type: jsonTableValueMapping?.ClrType ?? unwrapped,

            // A parameter collection has no element mapping until its consumer
            // is scanned. Applying the provider default here would conflict
            // with an explicit per-property mapping such as Char36.
            typeMapping: jsonTableValueMapping,
            nullable: isNullable);

        var valueProjection = MySqlJsonTableValueEncoding.Decode(
            valueColumn,
            unwrapped,
            elementTypeMapping,
            _sqlExpressionFactory);

        var keyColumn = new ColumnExpression(
            name: PrimitiveCollectionOrdinalityColumnName,
            tableAlias: tableAlias,
            type: typeof(int),
            typeMapping: keyTypeMapping,
            nullable: false);

        var identifier = new List<(ColumnExpression Column, ValueComparer Comparer)>(1)
        {
            (keyColumn, keyTypeMapping.Comparer),
        };

        var tables = new List<TableExpressionBase>(1) { jsonTableExpression };

#pragma warning disable EF1001 // SelectExpression's table-list ctor is EF Core internal; the LINQ -> JSON_TABLE translation needs it.
        var select = new SelectExpression(
            tables: tables,
            projection: valueProjection,
            identifier: identifier,
            sqlAliasManager: _queryCompilationContext.SqlAliasManager);
#pragma warning restore EF1001

        select.AppendOrdering(new OrderingExpression(keyColumn, ascending: true));

        Expression shaper = new ProjectionBindingExpression(select, new ProjectionMember(), MakeNullable(sequenceType));

        if (shaper.Type != sequenceType)
        {
            shaper = Expression.Convert(shaper, sequenceType);
        }

        return new ShapedQueryExpression(select, shaper);
    }

    /// <summary>
    /// Turns a <see cref="JsonQueryExpression" /> (an owned-JSON entity collection) into a
    /// JSON_TABLE rowset. One typed column per primitive property (<c>PATH '$.PropertyName'</c>),
    /// one <c>JSON</c> column per nested complex/owned navigation (<c>JSON PATH '$.Nav'</c>),
    /// plus a <c>key FOR ORDINALITY</c> column for stable ordering. The base provider falls back
    /// to <c>JsonQueryLinqOperatorsNotSupported</c>; this override is what lets owned-JSON
    /// collections survive LINQ composition (`.Where`, `.Select`, `.OrderBy`, `.Count`, ...).
    /// </summary>
    protected override ShapedQueryExpression TransformJsonQueryToTable(
        JsonQueryExpression jsonQueryExpression
    )
    {
        // JSON_TABLE's row-source path must be a literal SQL string, so non-constant array
        // indices (parameter ElementAt, dynamic expression) cannot be spliced through CONCAT
        // there. The dynamic case is handled in MySqlQuerySqlGenerator.VisitJsonTableExpression
        // by wrapping the JSON source in JSON_EXTRACT(col, CONCAT('$...')) and using '$[*]' as
        // the static row-source path; both engines accept this composition.
        var lastNamedSegment =
            jsonQueryExpression.Path.LastOrDefault(static segment => segment.PropertyName is not null);

        var aliasHint = lastNamedSegment.PropertyName ?? jsonQueryExpression.JsonColumn.Name;
        var alias = _queryCompilationContext.SqlAliasManager.GenerateTableAlias(aliasHint);

        List<MySqlJsonTableExpression.ColumnInfo> columns = [];

        AddPropertyColumns(jsonQueryExpression, columns);
        AddNestedJsonColumns(jsonQueryExpression, columns);

        // Ordinality column for stable ordering across the rowset. JSON_TABLE FOR ORDINALITY is
        // 1-based; the spec test corpus does not depend on a particular start index, only on
        // deterministic ordering. MySQL compares JSON_TABLE column names case-insensitively, so
        // a JSON property named "Key" cannot share the usual synthetic "key" name.
        var ordinalityColumnName = CreateOrdinalityColumnName(columns);
        var keyTypeMapping = _typeMappingSource.FindMapping(typeof(int))!;
        columns.Add(
            new MySqlJsonTableExpression.ColumnInfo(
                Name: ordinalityColumnName,
                TypeMapping: keyTypeMapping,
                Path: null,
                AsJson: false,
                ForOrdinality: true));

        var jsonExpression = CreateJsonTableSource(jsonQueryExpression);

        var jsonTableExpression = new MySqlJsonTableExpression(
            alias: alias,
            jsonExpression: jsonExpression,
            path: jsonQueryExpression.Path,
            columnInfos: columns);

#pragma warning disable EF1001 // RelationalQueryableMethodTranslatingExpressionVisitor.CreateSelect(JsonQueryExpression, ...) is EF Core internal; the JSON_TABLE shaper needs it.
        var select = CreateSelect(
            jsonQueryExpression,
            jsonTableExpression,
            identifierColumnName: ordinalityColumnName,
            identifierColumnType: typeof(int),
            identifierColumnTypeMapping: keyTypeMapping);
#pragma warning restore EF1001

        select.AppendOrdering(
            new OrderingExpression(
                select.CreateColumnExpression(
                    jsonTableExpression,
                    ordinalityColumnName,
                    typeof(int),
                    keyTypeMapping,
                    columnNullable: false),
                ascending: true));

        return new ShapedQueryExpression(
            select,
            new RelationalStructuralTypeShaperExpression(
                jsonQueryExpression.StructuralType,
                new ProjectionBindingExpression(select, new ProjectionMember(), typeof(ValueBuffer)),
                nullable: false));
    }

    /// <summary>Adds one column per mapped scalar or primitive-collection property of the JSON structure.</summary>
    private void AddPropertyColumns(
        JsonQueryExpression jsonQueryExpression,
        List<MySqlJsonTableExpression.ColumnInfo> columns
    )
    {
        var structuralType = jsonQueryExpression.StructuralType;

        // WHY: Resolve mapped JSON columns and append their descriptors in one metadata traversal.
        // ReSharper disable once LoopCanBeConvertedToQuery
        foreach (var prop in structuralType.GetPropertiesInHierarchy())
        {
            if (jsonQueryExpression.FindJsonElement(prop) is not { PropertyName: { } jsonPropertyName } element)
            {
                continue;
            }

            var typeMapping = element.StoreTypeMapping
                ?? throw new UnreachableException("A JSON element must declare a relational type mapping.");

            var asJson = typeMapping.ElementTypeMapping is not null;
            var extractionTypeMapping = asJson
                ? typeMapping
                : MySqlJsonTableValueEncoding.GetDocumentExtractionTypeMapping(
                    typeMapping,
                    _typeMappingSource);

            columns.Add(
                new MySqlJsonTableExpression.ColumnInfo(
                    Name: jsonPropertyName,
                    TypeMapping: extractionTypeMapping,
                    Path: [new PathSegment(jsonPropertyName)],
                    AsJson: asJson,
                    ForOrdinality: false,
                    ResultTypeMapping: asJson
                        ? null
                        : typeMapping));
        }
    }

    /// <summary>Adds one JSON-typed column per nested owned or complex structure.</summary>
    private static void AddNestedJsonColumns(
        JsonQueryExpression jsonQueryExpression,
        List<MySqlJsonTableExpression.ColumnInfo> columns
    )
    {
        var structuralType = jsonQueryExpression.StructuralType;

        var nestedJsonPropertyNames = structuralType switch
        {
            IEntityType entityType => entityType
                .GetNavigationsInHierarchy()
                .Where(n => n.ForeignKey.IsOwnership
                    && n.TargetEntityType.IsMappedToJson()
                    && n.ForeignKey.PrincipalToDependent == n)
                .Select(n => n.TargetEntityType.GetJsonPropertyName()
                    ?? throw new UnreachableException(
                        "Owned-JSON navigation target must declare a JSON property name.")),
            IComplexType complexType => complexType
                .GetComplexProperties()
                .Select(p => p.ComplexType.GetJsonPropertyName()
                    ?? throw new UnreachableException(
                        "Owned-JSON complex sub-type must declare a JSON property name.")),
            _ => throw new UnreachableException(
                "JsonQueryExpression.StructuralType must be IEntityType or IComplexType."),
        };

        // WHY: Consume deferred nested-property names once while appending to the existing descriptor list.
        // ReSharper disable once LoopCanBeConvertedToQuery
        foreach (var name in nestedJsonPropertyNames)
        {
            columns.Add(
                new MySqlJsonTableExpression.ColumnInfo(
                    Name: name,
                    TypeMapping: jsonQueryExpression.JsonColumn.TypeMapping
                    ?? throw new UnreachableException("A JSON query column must declare a relational type mapping."),
                    Path: [new PathSegment(name)],
                    AsJson: true,
                    ForOrdinality: false));
        }
    }

    /// <summary>Returns the JSON document JSON_TABLE reads, reparsed when it comes from a view.</summary>
    private SqlExpression CreateJsonTableSource(
        JsonQueryExpression jsonQueryExpression
    )
    {
        // MySQL exposes a JSON column projected by a view as a string-typed expression.
        // Reparse only that boundary; JSON_TABLE rejects the direct view-column argument.
        return jsonQueryExpression.StructuralType.ContainingEntityType.GetViewName() is null
            ? jsonQueryExpression.JsonColumn
            : _sqlExpressionFactory.Function(
                "JSON_EXTRACT",
                [
                    jsonQueryExpression.JsonColumn,
                    _sqlExpressionFactory.Constant("$"),
                ],
                nullable: true,
                argumentsPropagateNullability:
                [
                    true,
                    false,
                ],
                typeof(string),
                jsonQueryExpression.JsonColumn.TypeMapping);
    }

    private static string CreateOrdinalityColumnName(
        IReadOnlyList<MySqlJsonTableExpression.ColumnInfo> columns
    )
    {
        const string preferredName = "key";

        if (columns.All(column => !string.Equals(column.Name, preferredName, StringComparison.OrdinalIgnoreCase)))
        {
            return preferredName;
        }

        const string fallbackPrefix = "__doka_ordinality";
        var candidate = fallbackPrefix;
        var suffix = 0;

        while (columns.Any(column => string.Equals(column.Name, candidate, StringComparison.OrdinalIgnoreCase)))
        {
            candidate = $"{fallbackPrefix}_{++suffix}";
        }

        return candidate;
    }

    private static string GetOrdinalityColumnName(
        MySqlJsonTableExpression jsonTable
    ) => (jsonTable.ColumnInfos
            ?? throw new UnreachableException("A translated JSON_TABLE rowset must declare its columns."))
        .Single(static column => column.ForOrdinality)
        .Name;

    // Mirrors System.SharedTypeExtensions.TryGetSequenceType (EF Core internal); inlined so the
    // translator does not depend on the internal extension surface.
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2070",
        Justification =
            "The Types passed here come from EF Core's primitive-collection translation pipeline and are well-known IEnumerable<T>/T[] shapes preserved by the runtime.")]
    private static Type? TryGetSequenceType(
        Type type
    )
    {
        if (type.IsArray)
        {
            return type.GetElementType();
        }

        if (type.IsGenericType
            && type.GetGenericTypeDefinition() == typeof(IEnumerable<>))
        {
            return type.GenericTypeArguments[0];
        }

        // WHY: Inspect the reflected interface array directly and stop at the first supported sequence type.
        // ReSharper disable once LoopCanBeConvertedToQuery
        foreach (var iface in type.GetInterfaces())
        {
            if (iface.IsGenericType
                && iface.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            {
                return iface.GenericTypeArguments[0];
            }
        }

        return null;
    }

    private static bool IsNullableType(
        Type type
    ) => !type.IsValueType || Nullable.GetUnderlyingType(type) is not null;

    [UnconditionalSuppressMessage(
        "AOT",
        "IL3050",
        Justification =
            "Nullable<T> generic instantiation is preserved by the runtime; EF Core relies on this same construction throughout the query pipeline.")]
    private static Type MakeNullable(
        Type type
    ) => type.IsValueType && Nullable.GetUnderlyingType(type) is null
        ? typeof(Nullable<>).MakeGenericType(type)
        : type;
}
