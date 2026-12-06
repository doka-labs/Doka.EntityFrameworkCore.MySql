namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// Adds provider-specific property configuration extensions for MySQL-family metadata.
/// </summary>
public static class MySqlPropertyBuilderExtensions
{
    /// <summary>
    /// Configures the provider-managed value-generation strategy for a property.
    /// </summary>
    /// <param name="propertyBuilder">The property builder.</param>
    /// <param name="strategy">The provider-specific value-generation strategy.</param>
    /// <returns>The same <see cref="PropertyBuilder" /> instance.</returns>
    public static PropertyBuilder HasMySqlValueGenerationStrategy(
        this PropertyBuilder propertyBuilder,
        MySqlValueGenerationStrategy strategy
    )
    {
        ArgumentNullException.ThrowIfNull(propertyBuilder);

        if (!Enum.IsDefined(strategy))
        {
            throw new ArgumentOutOfRangeException(nameof(strategy));
        }

        propertyBuilder.Metadata.SetMySqlValueGenerationStrategy(strategy);

        switch (strategy)
        {
            case MySqlValueGenerationStrategy.None:
                propertyBuilder.ValueGeneratedNever();
                break;
            case MySqlValueGenerationStrategy.AutoIncrement:
            case MySqlValueGenerationStrategy.ClientGuid:
            case MySqlValueGenerationStrategy.HiLo:
                propertyBuilder.ValueGeneratedOnAdd();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(strategy));
        }

        return propertyBuilder;
    }

    /// <summary>
    /// Configures the provider-managed value-generation strategy for a typed property.
    /// </summary>
    /// <typeparam name="TProperty">The property CLR type.</typeparam>
    /// <param name="propertyBuilder">The property builder.</param>
    /// <param name="strategy">The provider-specific value-generation strategy.</param>
    /// <returns>The same <see cref="PropertyBuilder{TProperty}" /> instance.</returns>
    public static PropertyBuilder<TProperty> HasMySqlValueGenerationStrategy<TProperty>(
        this PropertyBuilder<TProperty> propertyBuilder,
        MySqlValueGenerationStrategy strategy
    )
    {
        ArgumentNullException.ThrowIfNull(propertyBuilder);

        ((PropertyBuilder)propertyBuilder).HasMySqlValueGenerationStrategy(strategy);

        return propertyBuilder;
    }

    /// <summary>
    /// Configures an integer property to use MySQL-family auto-increment semantics.
    /// </summary>
    /// <param name="propertyBuilder">The property builder.</param>
    /// <returns>The same <see cref="PropertyBuilder" /> instance.</returns>
    public static PropertyBuilder UseMySqlAutoIncrementColumn(
        this PropertyBuilder propertyBuilder
    )
    {
        ArgumentNullException.ThrowIfNull(propertyBuilder);

        return propertyBuilder.HasMySqlValueGenerationStrategy(MySqlValueGenerationStrategy.AutoIncrement);
    }

    /// <summary>
    /// Configures an integer property to use MySQL-family auto-increment semantics.
    /// </summary>
    /// <typeparam name="TProperty">The property CLR type.</typeparam>
    /// <param name="propertyBuilder">The property builder.</param>
    /// <returns>The same <see cref="PropertyBuilder{TProperty}" /> instance.</returns>
    public static PropertyBuilder<TProperty> UseMySqlAutoIncrementColumn<TProperty>(
        this PropertyBuilder<TProperty> propertyBuilder
    )
    {
        ArgumentNullException.ThrowIfNull(propertyBuilder);

        ((PropertyBuilder)propertyBuilder).UseMySqlAutoIncrementColumn();

        return propertyBuilder;
    }

    /// <summary>
    /// Configures a GUID property to use explicit client-side value generation.
    /// </summary>
    /// <param name="propertyBuilder">The property builder.</param>
    /// <returns>The same <see cref="PropertyBuilder" /> instance.</returns>
    public static PropertyBuilder UseMySqlClientGuidValueGeneration(
        this PropertyBuilder propertyBuilder
    )
    {
        ArgumentNullException.ThrowIfNull(propertyBuilder);

        return propertyBuilder.HasMySqlValueGenerationStrategy(MySqlValueGenerationStrategy.ClientGuid);
    }

    /// <summary>
    /// Configures a GUID property to use explicit client-side value generation.
    /// </summary>
    /// <typeparam name="TProperty">The property CLR type.</typeparam>
    /// <param name="propertyBuilder">The property builder.</param>
    /// <returns>The same <see cref="PropertyBuilder{TProperty}" /> instance.</returns>
    public static PropertyBuilder<TProperty> UseMySqlClientGuidValueGeneration<TProperty>(
        this PropertyBuilder<TProperty> propertyBuilder
    )
    {
        ArgumentNullException.ThrowIfNull(propertyBuilder);

        ((PropertyBuilder)propertyBuilder).UseMySqlClientGuidValueGeneration();

        return propertyBuilder;
    }

    /// <summary>
    /// Configures an integer property to use Hi/Lo value generation backed by a sequence.
    /// MariaDB uses a native sequence; MySQL has none, so the provider emulates it.
    /// </summary>
    /// <param name="propertyBuilder">The property builder.</param>
    /// <param name="name">The sequence name (defaults to a convention-based name if <c>null</c>).</param>
    /// <param name="schema">The sequence schema (unused on MySQL; included for API compatibility).</param>
    /// <returns>The same <see cref="PropertyBuilder" /> instance.</returns>
    [SuppressMessage(
        "ApiDesign",
        "RS0026:Do not add multiple overloads with optional parameters",
        Justification =
            "EF Core community standard: HiLo sequence name and schema are optional and default to convention. See ADR D-008.")]
    public static PropertyBuilder UseHiLo(
        this PropertyBuilder propertyBuilder,
        string? name = null,
        string? schema = null
    )
    {
        ArgumentNullException.ThrowIfNull(propertyBuilder);

        var property = propertyBuilder.Metadata;
        name ??= $"EntityFrameworkHiLoSequence_{property.DeclaringType.ShortName()}";

        var model = property.DeclaringType.Model;

        if (model.FindSequence(name, schema) is null)
        {
            model.AddSequence(name, schema)
                .IncrementBy = 10;
        }

        propertyBuilder.HasMySqlValueGenerationStrategy(MySqlValueGenerationStrategy.HiLo);
        property.SetAnnotation(MySqlAnnotationNames.HiLoSequenceName, name);

        return propertyBuilder;
    }

    /// <summary>
    /// Configures an integer property to use Hi/Lo value generation backed by a sequence.
    /// MariaDB uses a native sequence; MySQL has none, so the provider emulates it.
    /// </summary>
    /// <typeparam name="TProperty">The property CLR type.</typeparam>
    /// <param name="propertyBuilder">The property builder.</param>
    /// <param name="name">The sequence name.</param>
    /// <param name="schema">The sequence schema (unused on MySQL).</param>
    /// <returns>The same <see cref="PropertyBuilder{TProperty}" /> instance.</returns>
    [SuppressMessage(
        "ApiDesign",
        "RS0026:Do not add multiple overloads with optional parameters",
        Justification =
            "EF Core community standard: HiLo sequence name and schema are optional and default to convention. See ADR D-008.")]
    public static PropertyBuilder<TProperty> UseHiLo<TProperty>(
        this PropertyBuilder<TProperty> propertyBuilder,
        string? name = null,
        string? schema = null
    )
    {
        ArgumentNullException.ThrowIfNull(propertyBuilder);

        ((PropertyBuilder)propertyBuilder).UseHiLo(name, schema);

        return propertyBuilder;
    }

    /// <summary>
    /// Configures the provider-level GUID storage format for a property.
    /// </summary>
    /// <param name="propertyBuilder">The property builder.</param>
    /// <param name="format">The GUID storage format.</param>
    /// <returns>The same <see cref="PropertyBuilder" /> instance.</returns>
    /// <remarks>
    /// <see cref="MySqlGuidFormat.Uuid" /> selects MariaDB's native
    /// <c>uuid</c> type on MariaDB 10.7 or later. Changing an existing column
    /// to this format requires a reviewed data migration.
    /// </remarks>
    public static PropertyBuilder HasMySqlGuidFormat(
        this PropertyBuilder propertyBuilder,
        MySqlGuidFormat format
    )
    {
        ArgumentNullException.ThrowIfNull(propertyBuilder);

        if (!Enum.IsDefined(format))
        {
            throw new ArgumentOutOfRangeException(nameof(format));
        }

        ApplyGuidFormat(propertyBuilder.Metadata, format);

        return propertyBuilder;
    }

    /// <summary>
    /// Configures the provider-level GUID storage format for a typed property.
    /// </summary>
    /// <typeparam name="TProperty">The property CLR type.</typeparam>
    /// <param name="propertyBuilder">The property builder.</param>
    /// <param name="format">The GUID storage format.</param>
    /// <returns>The same <see cref="PropertyBuilder{TProperty}" /> instance.</returns>
    /// <remarks>
    /// <see cref="MySqlGuidFormat.Uuid" /> selects MariaDB's native
    /// <c>uuid</c> type on MariaDB 10.7 or later. Changing an existing column
    /// to this format requires a reviewed data migration.
    /// </remarks>
    public static PropertyBuilder<TProperty> HasMySqlGuidFormat<TProperty>(
        this PropertyBuilder<TProperty> propertyBuilder,
        MySqlGuidFormat format
    )
    {
        ArgumentNullException.ThrowIfNull(propertyBuilder);

        ((PropertyBuilder)propertyBuilder).HasMySqlGuidFormat(format);

        return propertyBuilder;
    }

    /// <summary>
    /// Configures the provider-level GUID storage format for a complex-type property.
    /// </summary>
    /// <param name="propertyBuilder">The complex-type property builder.</param>
    /// <param name="format">The GUID storage format.</param>
    /// <returns>The same <see cref="ComplexTypePropertyBuilder" /> instance.</returns>
    /// <remarks>
    /// <see cref="MySqlGuidFormat.Uuid" /> selects MariaDB's native
    /// <c>uuid</c> type on MariaDB 10.7 or later. Changing an existing column
    /// to this format requires a reviewed data migration.
    /// </remarks>
    public static ComplexTypePropertyBuilder HasMySqlGuidFormat(
        this ComplexTypePropertyBuilder propertyBuilder,
        MySqlGuidFormat format
    )
    {
        ArgumentNullException.ThrowIfNull(propertyBuilder);

        if (!Enum.IsDefined(format))
        {
            throw new ArgumentOutOfRangeException(nameof(format));
        }

        ApplyGuidFormat(propertyBuilder.Metadata, format);

        return propertyBuilder;
    }

    /// <summary>
    /// Configures the provider-level GUID storage format for a typed complex-type property.
    /// </summary>
    /// <typeparam name="TProperty">The property CLR type.</typeparam>
    /// <param name="propertyBuilder">The typed complex-type property builder.</param>
    /// <param name="format">The GUID storage format.</param>
    /// <returns>The same <see cref="ComplexTypePropertyBuilder{TProperty}" /> instance.</returns>
    /// <remarks>
    /// <see cref="MySqlGuidFormat.Uuid" /> selects MariaDB's native
    /// <c>uuid</c> type on MariaDB 10.7 or later. Changing an existing column
    /// to this format requires a reviewed data migration.
    /// </remarks>
    public static ComplexTypePropertyBuilder<TProperty> HasMySqlGuidFormat<TProperty>(
        this ComplexTypePropertyBuilder<TProperty> propertyBuilder,
        MySqlGuidFormat format
    )
    {
        ArgumentNullException.ThrowIfNull(propertyBuilder);

        ((ComplexTypePropertyBuilder)propertyBuilder).HasMySqlGuidFormat(format);

        return propertyBuilder;
    }

    private static void ApplyGuidFormat(
        IMutableProperty property,
        MySqlGuidFormat format
    )
    {
        switch (format)
        {
            case MySqlGuidFormat.Binary16:
                property.SetIsFixedLength(true);
                property.SetMaxLength(16);
                property.SetColumnType("binary(16)");
                break;
            case MySqlGuidFormat.Char36:
                property.SetIsFixedLength(true);
                property.SetMaxLength(36);
                property.SetColumnType("char(36)");
                break;
            case MySqlGuidFormat.Uuid:
                // UUID is a native type, not a sized or fixed-length text column.
                property.SetIsFixedLength(null);
                property.SetMaxLength(null);
                property.SetColumnType("uuid");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported GUID storage format.");
        }

        property.SetMySqlGuidFormat(format);
        property.SetProviderClrType(null);
        property.SetValueConverter((ValueConverter?)null);
    }

    /// <summary>
    /// Marks a column as <c>INVISIBLE</c> (MySQL 8.0.23+ and MariaDB 10.3.3+).
    /// Invisible columns are excluded from <c>SELECT *</c> and <c>INSERT</c>
    /// without explicit column lists.
    /// </summary>
    /// <param name="propertyBuilder">The property builder.</param>
    /// <param name="invisible">Whether the column should be invisible.</param>
    /// <returns>The same <see cref="PropertyBuilder" /> instance.</returns>
    [SuppressMessage(
        "ApiDesign",
        "RS0026:Do not add multiple overloads with optional parameters",
        Justification =
            "MySQL-family INVISIBLE fluent API: the toggle defaults to true so the no-argument call site reads naturally. See ADR D-008.")]
    public static PropertyBuilder IsInvisible(
        this PropertyBuilder propertyBuilder,
        bool invisible = true
    )
    {
        ArgumentNullException.ThrowIfNull(propertyBuilder);

        propertyBuilder.Metadata.SetAnnotation(MySqlAnnotationNames.Invisible, invisible);

        return propertyBuilder;
    }

    /// <summary>
    /// Marks a column as <c>INVISIBLE</c> (MySQL 8.0.23+ and MariaDB 10.3.3+).
    /// </summary>
    /// <typeparam name="TProperty">The property CLR type.</typeparam>
    /// <param name="propertyBuilder">The property builder.</param>
    /// <param name="invisible">Whether the column should be invisible.</param>
    /// <returns>The same <see cref="PropertyBuilder{TProperty}" /> instance.</returns>
    [SuppressMessage(
        "ApiDesign",
        "RS0026:Do not add multiple overloads with optional parameters",
        Justification =
            "MySQL-family INVISIBLE fluent API: the toggle defaults to true so the no-argument call site reads naturally. See ADR D-008.")]
    public static PropertyBuilder<TProperty> IsInvisible<TProperty>(
        this PropertyBuilder<TProperty> propertyBuilder,
        bool invisible = true
    )
    {
        ArgumentNullException.ThrowIfNull(propertyBuilder);

        ((PropertyBuilder)propertyBuilder).IsInvisible(invisible);

        return propertyBuilder;
    }
}
