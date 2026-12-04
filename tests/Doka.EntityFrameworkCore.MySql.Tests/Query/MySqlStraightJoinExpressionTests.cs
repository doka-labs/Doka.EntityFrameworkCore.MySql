using System.Runtime.Loader;

namespace Doka.EntityFrameworkCore.MySql.Tests;

/// <summary>Verifies the actual immutable SQL node and EF quotation/rewrite boundaries.</summary>
public sealed class MySqlStraightJoinExpressionTests
{
    /// <summary>Cloning replaces the candidate source while retaining direction and annotations.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Actual_clone_preserves_direction_and_annotations(
        bool prunable
    )
    {
        // Arrange
        using var context = CreateContext();
        var factory = context.GetService<ISqlExpressionFactory>();
        var source = Source("inner");
        var edge = new MySqlStraightJoinExpression(
            source,
            factory.Constant(false),
            prunable,
            new Dictionary<string, IAnnotation> { ["Doka:Optional"] = new Annotation("Doka:Optional", null) });

        var replacement = source.WithAlias("replacement");

        // Act
        var clone = edge.Clone(null, new ReplaceSource(source, replacement));

        // Assert
        var clonedEdge = Assert.IsType<MySqlStraightJoinExpression>(clone);
        Assert.Same(replacement, clonedEdge.Table);
        Assert.Equal(prunable, clonedEdge.IsPrunable);
        Assert.NotNull(clonedEdge.FindAnnotation("Doka:Optional"));
    }

    /// <summary>Updating a directed edge retains its exact node and pruning contract.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Actual_update_preserves_direction_and_pruning(
        bool prunable
    )
    {
        // Arrange
        using var context = CreateContext();
        var factory = context.GetService<ISqlExpressionFactory>();
        var source = Source("inner");
        var edge = new MySqlStraightJoinExpression(
            source,
            factory.Constant(false),
            prunable,
            new Dictionary<string, IAnnotation> { ["Doka:Optional"] = new Annotation("Doka:Optional", null) });

        var replacement = source.WithAlias("replacement");

        // Act
        var updated = edge.Update(replacement, factory.Constant(true));

        // Assert
        Assert.IsType<MySqlStraightJoinExpression>(updated);
        Assert.Same(replacement, updated.Table);
        Assert.Equal(prunable, updated.IsPrunable);
    }

    /// <summary>Adding annotations preserves the exact directed-edge type and caller value.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Actual_annotation_preserves_the_directed_edge(
        bool prunable
    )
    {
        // Arrange
        using var context = CreateContext();
        var edge = new MySqlStraightJoinExpression(
            Source("inner"),
            context
                .GetService<ISqlExpressionFactory>()
                .Constant(false),
            prunable,
            new Dictionary<string, IAnnotation> { ["Doka:Optional"] = new Annotation("Doka:Optional", null) });

        // Act
        var annotated = edge.AddAnnotation("Doka:Value", "kept");

        // Assert
        Assert.IsType<MySqlStraightJoinExpression>(annotated);
        Assert.NotNull(annotated.FindAnnotation("Doka:Optional"));
        Assert.Equal(
            "kept",
            annotated.FindAnnotation("Doka:Value")
                ?.Value);
    }

    /// <summary>Rejects assigning an alias to a directed edge rather than its candidate table.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Actual_edge_rejects_an_alias(
        bool prunable
    )
    {
        // Arrange
        using var context = CreateContext();
        var edge = new MySqlStraightJoinExpression(
            Source("inner"),
            context
                .GetService<ISqlExpressionFactory>()
                .Constant(false),
            prunable,
            new Dictionary<string, IAnnotation> { ["Doka:Optional"] = new Annotation("Doka:Optional", null) });

        // Act
        var exception = Record.Exception(() => edge.WithAlias("invalid"));

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
    }

    /// <summary>Actual Quote reconstruction preserves the edge, predicate, pruning and nullable annotation values.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Experimental("EF9100")]
    public void Actual_quote_round_trip_preserves_the_directed_edge(
        bool prunable
    )
    {
        // Arrange
        using var context = CreateContext();
        var edge = new MySqlStraightJoinExpression(
            Source("inner"),
            context
                .GetService<ISqlExpressionFactory>()
                .Constant(true),
            prunable,
            new Dictionary<string, IAnnotation>
            {
                ["Doka:Value"] = new Annotation("Doka:Value", 23),
                ["Doka:Optional"] = new Annotation("Doka:Optional", null),
            });

        var quoted = new BindMappings(context.GetService<IRelationalTypeMappingSource>()).Visit(edge.Quote());

        // Act
        var rebuilt = Expression
            .Lambda<Func<MySqlStraightJoinExpression>>(quoted)
            .Compile()();

        // Assert
        Assert.Equal("inner", rebuilt.Table.Alias);
        Assert.Equal(prunable, rebuilt.IsPrunable);
        Assert.Equal(
            23,
            rebuilt.FindAnnotation("Doka:Value")
                ?.Value);

        Assert.NotNull(rebuilt.FindAnnotation("Doka:Optional"));
        Assert.Null(rebuilt.FindAnnotation("Doka:Optional")!.Value);
        Assert.Equal(edge.ToString(), rebuilt.ToString());
    }

    /// <summary>One quoted DAG retains a shared completed source inside and outside the directed candidate edge.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Experimental("EF9100")]
    public void Actual_quote_and_csharp_generator_preserve_the_dependent_source_dag(
        bool generateCSharp
    )
    {
        // Arrange
        using var context = CreateContext();
        var factory = context.GetService<ISqlExpressionFactory>();
        var selected = new MySqlMaterializedSourceExpression("selected", 41, Source("selected_seed"));
        var dependency = (MySqlMaterializedSourceExpression)selected.WithAlias("dependency");
        var candidateBody = Source("candidate_seed", [dependency]);
        var candidates = new MySqlMaterializedSourceExpression("candidates", 42, candidateBody);
        var edge = new MySqlStraightJoinExpression(
            candidates,
            factory.Constant(
                true,
                context
                    .GetService<IRelationalTypeMappingSource>()
                    .FindMapping(typeof(bool))),
            annotations:
            new Dictionary<string, IAnnotation> { ["Doka:Edge"] = new Annotation("Doka:Edge", "kept") });

        var root = new MySqlMaterializedSourceExpression("result", 43, Source("result_seed", [selected, edge]));
        var generator = context.GetService<IQuerySqlGeneratorFactory>();
        var expectedSql = generator
            .Create()
            .GetCommand(root.Source)
            .CommandText;

        var accessors = new HashSet<string>();
        var namespaces = new HashSet<string>();

        // Act
        MySqlMaterializedSourceExpression rebuilt;
        string? csharp = null;
        SyntaxTree? syntax = null;

        if (generateCSharp)
        {
#pragma warning disable EF1001 // Exercise EF's actual late Constant-to-Quote design-time boundary.
            csharp = new CSharpHelper(context.GetService<ITypeMappingSource>()).Expression(
                Expression.Constant(root),
                namespaces,
                accessors,
                null,
                null);
#pragma warning restore EF1001

            namespaces.Add("Microsoft.EntityFrameworkCore.Storage");
            var generated = string.Join(Environment.NewLine, namespaces.Select(value => "using " + value + ";"))
                + " static class Generated { public static object Read(IRelationalTypeMappingSource relationalTypeMappingSource) => "
                + csharp
                + "; "
                + string.Join(Environment.NewLine, accessors)
                + " }";

            syntax = CSharpSyntaxTree.ParseText(generated, cancellationToken: TestContext.Current.CancellationToken);
            rebuilt = CompileAndReconstruct(syntax, context.GetService<IRelationalTypeMappingSource>());
        }
        else
        {
            var quote = new BindMappings(context.GetService<IRelationalTypeMappingSource>()).Visit(root.Quote());
            rebuilt = Expression
                .Lambda<Func<MySqlMaterializedSourceExpression>>(quote)
                .Compile()();
        }

        var actualSql = generator
            .Create()
            .GetCommand(rebuilt.Source)
            .CommandText;

        // Assert
        var rebuiltSelected = Assert.IsType<MySqlMaterializedSourceExpression>(rebuilt.Source.Tables[0]);
        var rebuiltEdge = Assert.IsType<MySqlStraightJoinExpression>(rebuilt.Source.Tables[1]);
        var rebuiltCandidate = Assert.IsType<MySqlMaterializedSourceExpression>(rebuiltEdge.Table);
        var rebuiltDependency = Assert.IsType<MySqlMaterializedSourceExpression>(rebuiltCandidate.Source.Tables[0]);
        Assert.Same(rebuiltSelected.Definition, rebuiltDependency.Definition);
        Assert.Equal(expectedSql, actualSql);
        Assert.Contains("STRAIGHT_JOIN", expectedSql, StringComparison.Ordinal);
        Assert.Equal(
            "kept",
            rebuiltEdge.FindAnnotation("Doka:Edge")
                ?.Value);

        if (generateCSharp)
        {
            Assert.NotNull(csharp);
            Assert.NotNull(syntax);
            Assert.Equal(3, Regex.Count(csharp, @"new\s+(?:[\w.]+\.)?MySqlMaterializedSourceDefinition\s*\("));
            Assert.Contains(nameof(MySqlStraightJoinExpression), csharp, StringComparison.Ordinal);
            Assert.DoesNotContain(
                syntax.GetDiagnostics(TestContext.Current.CancellationToken),
                value => value.Severity == DiagnosticSeverity.Error);
        }
    }

    /// <summary>Existing completed-source annotations also survive the actual generated-C# path.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Experimental("EF9100")]
    public void Completed_source_annotations_survive_actual_csharp_reconstruction(
        bool nullValue
    )
    {
        // Arrange
        using var context = CreateContext();
        object? value = nullValue
            ? null
            : "kept";

        var original = new MySqlMaterializedSourceExpression("source", 51, Source("source_seed"));
        var expression = (MySqlMaterializedSourceExpression)original.AddAnnotation("Doka:Optional", value);
        var accessors = new HashSet<string>();
        var namespaces = new HashSet<string> { "Microsoft.EntityFrameworkCore.Storage" };

        // Act
#pragma warning disable EF1001 // Exercise the actual existing Constant-to-Quote consumer, without a directed join.
        var csharp = new CSharpHelper(context.GetService<ITypeMappingSource>()).Expression(
            Expression.Constant(expression),
            namespaces,
            accessors,
            null,
            null);
#pragma warning restore EF1001
        var generated = string.Join(Environment.NewLine, namespaces.Select(name => "using " + name + ";"))
            + " static class Generated { public static object Read(IRelationalTypeMappingSource relationalTypeMappingSource) => "
            + csharp
            + "; "
            + string.Join(Environment.NewLine, accessors)
            + " }";

        var reconstructed = CompileAndReconstruct(
            CSharpSyntaxTree.ParseText(generated, cancellationToken: TestContext.Current.CancellationToken),
            context.GetService<IRelationalTypeMappingSource>());

        var expectedSql = context
            .GetService<IQuerySqlGeneratorFactory>()
            .Create()
            .GetCommand(expression.Source)
            .CommandText;

        var actualSql = context
            .GetService<IQuerySqlGeneratorFactory>()
            .Create()
            .GetCommand(reconstructed.Source)
            .CommandText;

        // Assert
        Assert.NotNull(reconstructed.FindAnnotation("Doka:Optional"));
        Assert.Equal(value, reconstructed.FindAnnotation("Doka:Optional")!.Value);
        Assert.Equal(expectedSql, actualSql);
    }

    /// <summary>Semantically compiles and executes the actual generated expression and unsafe accessors.</summary>
    private static MySqlMaterializedSourceExpression CompileAndReconstruct(
        SyntaxTree syntax,
        IRelationalTypeMappingSource mappings
    )
    {
        // WHY: The provider already grants its real test assembly access to internal SQL nodes.
        // Use that exact friend identity in a collectible context rather than weakening node visibility.
        var references = AppDomain
            .CurrentDomain
            .GetAssemblies()
            .Where(assembly => !assembly.IsDynamic && assembly.Location.Length != 0)
            .Select(assembly => assembly.Location)
            .Distinct(StringComparer.Ordinal)
            .Select(location => MetadataReference.CreateFromFile(location));

        var compilation = CSharpCompilation.Create(
            "Doka.EntityFrameworkCore.MySql.Tests",
            [syntax],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));

        using var binary = new MemoryStream();
        var emitted = compilation.Emit(binary);
        Assert.True(emitted.Success, string.Join(Environment.NewLine, emitted.Diagnostics));
        binary.Position = 0;
        var load = new AssemblyLoadContext("straight-join-quoted-command", isCollectible: true);

        try
        {
            var assembly = load.LoadFromStream(binary);
            var read = assembly.GetType("Generated", throwOnError: true)!
                .GetMethod("Read", BindingFlags.Public | BindingFlags.Static)!;

            return Assert.IsType<MySqlMaterializedSourceExpression>(read.Invoke(null, [mappings]));
        }
        finally
        {
            load.Unload();
        }
    }

    /// <summary>Builds a minimal immutable source without relying on model metadata or a connection.</summary>
    private static SelectExpression Source(
        string alias,
        List<TableExpressionBase>? tables = null
    )
    {
#pragma warning disable EF1001 // Exact immutable SQL-node fixture construction on the supported EF patch matrix.
        return SelectExpression.CreateImmutable(
            alias,
            tables ?? [],
            [new ProjectionExpression(new SqlConstantExpression(1, new IntTypeMapping("int")), "Id")],
            new SqlAliasManager());
#pragma warning restore EF1001
    }

    /// <summary>Creates only the provider's configured mapping and generator services.</summary>
    private static DbContext CreateContext() => new(
        new DbContextOptionsBuilder()
            .UseMySql(
                "Server=127.0.0.1;Database=unused;User ID=unused;",
                MySqlServerVersion.MySql(new Version(8, 4, 11)))
            .Options);

    /// <summary>Exercises inherited JoinExpressionBase.Clone through its real child visitor dispatch.</summary>
    private sealed class ReplaceSource : ExpressionVisitor
    {
        private readonly TableExpressionBase _original;
        private readonly TableExpressionBase _replacement;

        public ReplaceSource(
            TableExpressionBase original,
            TableExpressionBase replacement
        )
        {
            _original = original;
            _replacement = replacement;
        }

        /// <inheritdoc />
        public override Expression? Visit(
            Expression? node
        ) => ReferenceEquals(node, _original)
            ? _replacement
            : base.Visit(node);
    }

    /// <summary>Binds the same placeholder consumed by EF's generated command reconstruction.</summary>
    private sealed class BindMappings : ExpressionVisitor
    {
        private readonly IRelationalTypeMappingSource _source;

        public BindMappings(
            IRelationalTypeMappingSource source
        )
        {
            _source = source;
        }

        /// <inheritdoc />
        protected override Expression VisitParameter(
            ParameterExpression node
        ) => node.Name == "relationalTypeMappingSource"
            ? Expression.Constant(_source, node.Type)
            : base.VisitParameter(node);
    }
}
