namespace Doka.EntityFrameworkCore.MySql.SpecificationContract;

internal sealed class CommandOptions
{
    private readonly IReadOnlyDictionary<string, IReadOnlyList<string>> _values;

    public CommandOptions(
        IReadOnlyDictionary<string, IReadOnlyList<string>> values
    )
    {
        _values = values;
    }

    internal static CommandOptions Parse(
        string[] args
    )
    {
        var values = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        for (var index = 0; index < args.Length; index += 2)
        {
            if (!args[index]
                    .StartsWith("--", StringComparison.Ordinal)
                || index + 1 >= args.Length)
            {
                throw new ArgumentException($"Option '{args[index]}' requires a --name value pair.", nameof(args));
            }

            if (!values.TryGetValue(args[index], out var optionValues))
            {
                optionValues = [];
                values.Add(args[index], optionValues);
            }

            optionValues.Add(args[index + 1]);
        }

        return new CommandOptions(
            values.ToDictionary(pair => pair.Key, IReadOnlyList<string> (pair) => pair.Value, StringComparer.Ordinal));
    }

    internal string RequiredSingle(
        string name
    )
    {
        var optionValues = RequiredMany(name);

        return optionValues.Count != 1
            ? throw new ArgumentException($"Option '{name}' must occur exactly once; found {optionValues.Count}.")
            : optionValues[0];
    }

    internal IReadOnlyList<string> RequiredMany(
        string name
    )
    {
        if (!_values.TryGetValue(name, out var optionValues)
            || optionValues.Count == 0)
        {
            throw new ArgumentException($"Required option '{name}' is missing.");
        }

        return optionValues;
    }
}
