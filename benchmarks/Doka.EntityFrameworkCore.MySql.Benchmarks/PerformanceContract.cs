namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

internal sealed class PerformanceContract
{
    private static readonly JsonSerializerOptions s_serializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public int SchemaVersion { get; init; }

    public string ContractVersion { get; init; } = string.Empty;

    public Dictionary<string, PerformanceTargetContract> RequiredTargets { get; init; } = [];

    public Dictionary<string, PerformanceProfileContract> Profiles { get; init; } = [];

    public List<PerformanceWorkloadDefinition> Workloads { get; init; } = [];

    public SoakBudgetContract SoakBudgets { get; init; } = new();

    public static PerformanceContract Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "performance-contract.json");
        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                "The performance contract was not copied to the benchmark output.",
                path);
        }

        using var stream = File.OpenRead(path);
        return JsonSerializer.Deserialize<PerformanceContract>(stream, s_serializerOptions)
            ?? throw new InvalidDataException($"Performance contract '{path}' is empty.");
    }
}
