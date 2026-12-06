namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>Runs an external program to its end and returns what it wrote.</summary>
internal static class TestProcess
{
    /// <summary>Starts a program, feeds its standard input and waits for its exit.</summary>
    /// <param name="fileName">The program to start.</param>
    /// <param name="arguments">The arguments, each passed as its own value.</param>
    /// <param name="workingDirectory">The directory the program starts in.</param>
    /// <param name="environment">Environment variables added to those of this process, or null.</param>
    /// <param name="standardInput">Text written to the program's standard input, or null.</param>
    /// <param name="cancellationToken">The token to observe while the program runs.</param>
    public static async Task<TestProcessResult> RunAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        string workingDirectory,
        IReadOnlyDictionary<string, string>? environment,
        string? standardInput,
        CancellationToken cancellationToken
    )
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            WorkingDirectory = workingDirectory,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        if (environment is not null)
        {
            foreach (var (name, value) in environment)
            {
                startInfo.Environment[name] = value;
            }
        }

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"The program {fileName} could not be started.");

        // WHY: Both pipes drain while the program runs; a full pipe would block it.
        var standardOutput = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var standardError = process.StandardError.ReadToEndAsync(cancellationToken);
        if (standardInput is not null)
        {
            await process.StandardInput.WriteAsync(standardInput.AsMemory(), cancellationToken);
        }

        process.StandardInput.Close();
        await process.WaitForExitAsync(cancellationToken);

        return new TestProcessResult(process.ExitCode, await standardOutput + await standardError);
    }
}
