namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlMethodCallTranslator
{
    private static readonly MethodInfo s_stringIsNullOrEmptyMethod = typeof(string).GetRuntimeMethod(
        nameof(string.IsNullOrEmpty),
        [typeof(string)])!;

    private static readonly MethodInfo s_stringContainsMethod = typeof(string).GetRuntimeMethod(
        nameof(string.Contains),
        [typeof(string)])!;

    private static readonly MethodInfo s_stringStartsWithMethod = typeof(string).GetRuntimeMethod(
        nameof(string.StartsWith),
        [typeof(string)])!;

    private static readonly MethodInfo s_stringEndsWithMethod = typeof(string).GetRuntimeMethod(
        nameof(string.EndsWith),
        [typeof(string)])!;

    private static readonly MethodInfo s_stringEqualsInstanceMethod = typeof(string).GetRuntimeMethod(
        nameof(string.Equals),
        [typeof(string)])!;

    private static readonly MethodInfo s_stringEqualsStaticMethod = typeof(string).GetRuntimeMethod(
        nameof(string.Equals),
        [
            typeof(string),
            typeof(string),
        ])!;

    // String instance methods.
    private static readonly MethodInfo s_substringOneArgMethod =
        typeof(string).GetRuntimeMethod(nameof(string.Substring), [typeof(int)])!;

    private static readonly MethodInfo s_substringTwoArgMethod =
        typeof(string).GetRuntimeMethod(
            nameof(string.Substring),
            [
                typeof(int),
                typeof(int),
            ])!;

    private static readonly MethodInfo s_replaceMethod = typeof(string).GetRuntimeMethod(
        nameof(string.Replace),
        [
            typeof(string),
            typeof(string),
        ])!;

    private static readonly MethodInfo s_toLowerMethod =
        typeof(string).GetRuntimeMethod(nameof(string.ToLower), Type.EmptyTypes)!;

    private static readonly MethodInfo s_toUpperMethod =
        typeof(string).GetRuntimeMethod(nameof(string.ToUpper), Type.EmptyTypes)!;

    private static readonly MethodInfo s_trimMethod = typeof(string).GetRuntimeMethod(
        nameof(string.Trim),
        Type.EmptyTypes)!;

    private static readonly MethodInfo s_trimStartMethod =
        typeof(string).GetRuntimeMethod(nameof(string.TrimStart), Type.EmptyTypes)!;

    private static readonly MethodInfo s_trimEndMethod =
        typeof(string).GetRuntimeMethod(nameof(string.TrimEnd), Type.EmptyTypes)!;

    private static readonly MethodInfo s_indexOfMethod =
        typeof(string).GetRuntimeMethod(nameof(string.IndexOf), [typeof(string)])!;

    private static readonly MethodInfo s_padLeftMethod =
        typeof(string).GetRuntimeMethod(
            nameof(string.PadLeft),
            [
                typeof(int),
                typeof(char),
            ])!;

    private static readonly MethodInfo s_padRightMethod =
        typeof(string).GetRuntimeMethod(
            nameof(string.PadRight),
            [
                typeof(int),
                typeof(char),
            ])!;

    private static readonly MethodInfo s_stringConcatTwoArgMethod =
        typeof(string).GetRuntimeMethod(
            nameof(string.Concat),
            [
                typeof(string),
                typeof(string),
            ])!;

    private static readonly MethodInfo s_stringConcatThreeArgMethod = typeof(string).GetRuntimeMethod(
        nameof(string.Concat),
        [
            typeof(string),
            typeof(string),
            typeof(string),
        ])!;

    // DateTime instance methods.
    private static readonly MethodInfo s_dateTimeAddYearsMethod =
        typeof(DateTime).GetRuntimeMethod(nameof(DateTime.AddYears), [typeof(int)])!;

    private static readonly MethodInfo s_dateTimeAddMonthsMethod =
        typeof(DateTime).GetRuntimeMethod(nameof(DateTime.AddMonths), [typeof(int)])!;

    private static readonly MethodInfo s_dateTimeAddDaysMethod =
        typeof(DateTime).GetRuntimeMethod(nameof(DateTime.AddDays), [typeof(double)])!;

    private static readonly MethodInfo s_dateTimeAddHoursMethod =
        typeof(DateTime).GetRuntimeMethod(nameof(DateTime.AddHours), [typeof(double)])!;

    private static readonly MethodInfo s_dateTimeAddMinutesMethod =
        typeof(DateTime).GetRuntimeMethod(nameof(DateTime.AddMinutes), [typeof(double)])!;

    private static readonly MethodInfo s_dateTimeAddSecondsMethod =
        typeof(DateTime).GetRuntimeMethod(nameof(DateTime.AddSeconds), [typeof(double)])!;

    // DateOnly instance methods.
    private static readonly MethodInfo s_dateOnlyAddDaysMethod =
        typeof(DateOnly).GetRuntimeMethod(nameof(DateOnly.AddDays), [typeof(int)])!;

    private static readonly MethodInfo s_dateOnlyAddMonthsMethod =
        typeof(DateOnly).GetRuntimeMethod(nameof(DateOnly.AddMonths), [typeof(int)])!;

    private static readonly MethodInfo s_dateOnlyAddYearsMethod =
        typeof(DateOnly).GetRuntimeMethod(nameof(DateOnly.AddYears), [typeof(int)])!;

    // TimeOnly instance methods.
    private static readonly MethodInfo s_timeOnlyAddHoursMethod =
        typeof(TimeOnly).GetRuntimeMethod(nameof(TimeOnly.AddHours), [typeof(double)])!;

    private static readonly MethodInfo s_timeOnlyAddMinutesMethod =
        typeof(TimeOnly).GetRuntimeMethod(nameof(TimeOnly.AddMinutes), [typeof(double)])!;

    private static readonly MethodInfo s_timeOnlyAddMethod =
        typeof(TimeOnly).GetRuntimeMethod(nameof(TimeOnly.Add), [typeof(TimeSpan)])!;

    // EF.Functions extension methods.
    private static readonly MethodInfo s_regexpMethod = typeof(MySqlDbFunctionsExtensions).GetRuntimeMethod(
        nameof(MySqlDbFunctionsExtensions.Regexp),
        [
            typeof(DbFunctions),
            typeof(string),
            typeof(string),
        ])!;

    private static readonly MethodInfo s_matchMethod = typeof(MySqlDbFunctionsExtensions).GetRuntimeMethod(
        nameof(MySqlDbFunctionsExtensions.Match),
        [
            typeof(DbFunctions),
            typeof(string),
            typeof(string),
        ])!;

    private static readonly MethodInfo s_matchBooleanMethod = typeof(MySqlDbFunctionsExtensions).GetRuntimeMethod(
        nameof(MySqlDbFunctionsExtensions.MatchInBooleanMode),
        [
            typeof(DbFunctions),
            typeof(string),
            typeof(string),
        ])!;

    // JSON function extension methods.
    private static readonly MethodInfo s_jsonSetMethod = typeof(MySqlDbFunctionsExtensions).GetRuntimeMethod(
        nameof(MySqlDbFunctionsExtensions.JsonSet),
        [
            typeof(DbFunctions),
            typeof(string),
            typeof(string),
            typeof(object),
        ])!;

    private static readonly MethodInfo s_jsonReplaceMethod = typeof(MySqlDbFunctionsExtensions).GetRuntimeMethod(
        nameof(MySqlDbFunctionsExtensions.JsonReplace),
        [
            typeof(DbFunctions),
            typeof(string),
            typeof(string),
            typeof(object),
        ])!;

    private static readonly MethodInfo s_jsonRemoveMethod = typeof(MySqlDbFunctionsExtensions).GetRuntimeMethod(
        nameof(MySqlDbFunctionsExtensions.JsonRemove),
        [
            typeof(DbFunctions),
            typeof(string),
            typeof(string),
        ])!;

    private static readonly MethodInfo s_jsonDepthMethod = typeof(MySqlDbFunctionsExtensions).GetRuntimeMethod(
        nameof(MySqlDbFunctionsExtensions.JsonDepth),
        [
            typeof(DbFunctions),
            typeof(string),
        ])!;

    private static readonly MethodInfo s_jsonLengthMethod = typeof(MySqlDbFunctionsExtensions).GetRuntimeMethod(
        nameof(MySqlDbFunctionsExtensions.JsonLength),
        [
            typeof(DbFunctions),
            typeof(string),
        ])!;

    private static readonly MethodInfo s_jsonTypeMethod = typeof(MySqlDbFunctionsExtensions).GetRuntimeMethod(
        nameof(MySqlDbFunctionsExtensions.JsonType),
        [
            typeof(DbFunctions),
            typeof(string),
        ])!;

    private static readonly MethodInfo s_jsonKeysMethod = typeof(MySqlDbFunctionsExtensions).GetRuntimeMethod(
        nameof(MySqlDbFunctionsExtensions.JsonKeys),
        [
            typeof(DbFunctions),
            typeof(string),
        ])!;

    private static readonly MethodInfo s_jsonContainsMethod = typeof(MySqlDbFunctionsExtensions).GetRuntimeMethod(
        nameof(MySqlDbFunctionsExtensions.JsonContains),
        [
            typeof(DbFunctions),
            typeof(string),
            typeof(string),
        ])!;
}
