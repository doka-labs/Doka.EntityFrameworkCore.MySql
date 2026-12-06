namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>Carries the exit code and the combined output of a finished program.</summary>
/// <param name="ExitCode">The exit code of the program.</param>
/// <param name="Output">Standard output followed by standard error.</param>
internal sealed record TestProcessResult(
    int ExitCode,
    string Output
);
