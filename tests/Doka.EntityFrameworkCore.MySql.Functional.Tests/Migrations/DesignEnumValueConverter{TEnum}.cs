namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

internal sealed class DesignEnumValueConverter<TEnum> : ValueConverter<TEnum, string>
    where TEnum : struct, Enum
{
    public DesignEnumValueConverter()
        : base(
            value => GetName(value),
            value => GetValue(value)) { }

    private static string GetName(
        TEnum value
    )
    {
        var member = typeof(TEnum)
            .GetMember(value.ToString())
            .Single();

        var jsonName = member.GetCustomAttribute<JsonStringEnumMemberNameAttribute>()
            ?.Name;

        var enumMemberName = member.GetCustomAttribute<EnumMemberAttribute>()
            ?.Value;

        return jsonName ?? enumMemberName ?? value.ToString();
    }

    private static TEnum GetValue(
        string value
    ) => Enum
        .GetValues<TEnum>()
        .Single(candidate => string.Equals(GetName(candidate), value, StringComparison.OrdinalIgnoreCase));
}
