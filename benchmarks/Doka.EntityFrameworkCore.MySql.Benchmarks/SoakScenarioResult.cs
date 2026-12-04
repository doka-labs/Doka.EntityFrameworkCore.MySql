using System.Text.Json.Serialization;

namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

internal sealed class SoakScenarioResult
{
    public string Id { get; init; } = string.Empty;

    public bool Success { get; init; }

    public Dictionary<string, double> Metrics { get; init; } = [];

    public Dictionary<string, double> Budgets { get; init; } = [];

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Error { get; init; }
}
