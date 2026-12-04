namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

internal static class PerformanceReportWriter
{
    private static readonly JsonSerializerOptions s_serializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    public static async Task WriteAsync<T>(
        string outputPath,
        T value,
        CancellationToken cancellationToken
    )
    {
        var directory = Path.GetDirectoryName(outputPath);
        if (string.IsNullOrWhiteSpace(directory))
        {
            throw new ArgumentException("The output path must include a directory.", nameof(outputPath));
        }

        Directory.CreateDirectory(directory);
        var temporaryPath = Path.Combine(
            directory,
            $".{Path.GetFileName(outputPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            await using (var stream = File.Create(temporaryPath))
            {
                await JsonSerializer
                    .SerializeAsync(stream, value, s_serializerOptions, cancellationToken)
                    .ConfigureAwait(false);

                await stream
                    .WriteAsync("\n"u8.ToArray(), cancellationToken)
                    .ConfigureAwait(false);
            }

            File.Move(temporaryPath, outputPath, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    public static T Read<T>(
        string path
    )
    {
        using var stream = File.OpenRead(path);
        return JsonSerializer.Deserialize<T>(stream, s_serializerOptions)
            ?? throw new InvalidDataException($"Performance artifact '{path}' is empty.");
    }
}
