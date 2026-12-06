namespace Doka.EntityFrameworkCore.MySql.SpecificationContract;

internal sealed record AssemblyIdentity(
    string Name,
    string AssemblyVersion,
    string InformationalVersion
)
{
    internal static AssemblyIdentity Create(
        Assembly assembly
    ) => new(
        assembly.GetName()
            .Name!,
        assembly
            .GetName()
            .Version
            ?.ToString()
        ?? throw new InvalidOperationException($"Assembly '{assembly.GetName().Name}' has no assembly version."),
        assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion
        ?? throw new InvalidOperationException($"Assembly '{assembly.GetName().Name}' has no informational version."));
}
