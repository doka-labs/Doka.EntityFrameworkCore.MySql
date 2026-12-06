namespace Doka.EntityFrameworkCore.MySql.SpecificationContract;

/// <summary>
/// Centralizes the deterministic JSON representation shared by every specification contract.
/// </summary>
internal static class ContractJson
{
    private static readonly JsonSerializerOptions s_options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    internal static T Read<T>(
        string path
    ) => JsonSerializer.Deserialize<T>(File.ReadAllText(path), s_options)
        ?? throw new InvalidDataException($"Contract file '{path}' contains JSON null.");

    internal static void Write<T>(
        string path,
        T value
    )
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(
            path,
            JsonSerializer.Serialize(value, s_options) + Environment.NewLine,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    internal static string Serialize<T>(
        T value
    ) => JsonSerializer.Serialize(value, s_options);
}
