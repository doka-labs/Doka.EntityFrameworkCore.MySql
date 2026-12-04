using System.Threading;

namespace Doka.EntityFrameworkCore.MySql.SpecificationContract;

/// <summary>
/// Loads a provider test assembly while resolving its private dependencies from the same output
/// directory. EF Core assemblies already loaded by the contract tool retain one type identity.
/// </summary>
internal static class ProviderAssembly
{
    private static readonly Lock s_sync = new();
    private static readonly HashSet<string> s_probeDirectories = new(0, StringComparer.Ordinal);

    static ProviderAssembly()
    {
        AssemblyLoadContext.Default.Resolving += Resolve;
    }

    internal static Assembly Load(
        string path
    )
    {
        var fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("Provider test assembly not found.", fullPath);
        }

        var directory = Path.GetDirectoryName(fullPath)!;
        lock (s_sync)
        {
            s_probeDirectories.Add(directory);
        }

        return AssemblyLoadContext.Default.LoadFromAssemblyPath(fullPath);
    }

    private static Assembly? Resolve(
        AssemblyLoadContext context,
        AssemblyName name
    )
    {
        lock (s_sync)
        {
            foreach (var directory in s_probeDirectories)
            {
                var candidate = Path.Combine(directory, $"{name.Name}.dll");
                if (File.Exists(candidate))
                {
                    return context.LoadFromAssemblyPath(candidate);
                }
            }
        }

        return null;
    }
}
