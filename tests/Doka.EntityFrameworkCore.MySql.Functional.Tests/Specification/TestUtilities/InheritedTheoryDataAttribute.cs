using Xunit.Sdk;
using Xunit.v3;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.TestUtilities;

/// <summary>
/// Supplies a provider override with the theory rows declared by its nearest data-bearing
/// base method.
/// </summary>
/// <remarks>
/// A provider override sometimes changes only test metadata, such as an engine disposition.
/// xUnit does not inherit data attributes from the base declaration, so this attribute makes
/// that inheritance explicit to both the analyzer and the standard theory discoverer.
/// </remarks>
[AttributeUsage(AttributeTargets.Method)]
public sealed class InheritedTheoryDataAttribute : DataAttribute
{
    /// <summary>
    /// Resolves and returns every data row from the nearest matching base declaration
    /// that declares theory data.
    /// </summary>
    /// <param name="testMethod">Provider override requesting inherited theory data.</param>
    /// <param name="disposalTracker">Tracks resources owned by the supplied theory data.</param>
    /// <returns>The exact data rows declared by the nearest data-bearing base method.</returns>
    public override async ValueTask<IReadOnlyCollection<ITheoryDataRow>> GetData(
        MethodInfo testMethod,
        DisposalTracker disposalTracker
    )
    {
        ArgumentNullException.ThrowIfNull(testMethod);

        var baseMethod = TheoryDataInheritance.FindNearestDataDeclaration(testMethod)
            ?? throw new InvalidOperationException(
                $"Method '{testMethod.DeclaringType?.FullName}.{testMethod.Name}' has no "
                + "matching base declaration with theory data.");

        var dataAttributes = baseMethod
            .GetCustomAttributes<DataAttribute>(inherit: false)
            .ToArray();

        List<ITheoryDataRow> dataRows = [];
        foreach (var dataAttribute in dataAttributes)
        {
            dataRows.AddRange(
                await dataAttribute
                    .GetData(baseMethod, disposalTracker)
                    .ConfigureAwait(false));
        }

        return dataRows;
    }

    /// <inheritdoc />
    public override bool SupportsDiscoveryEnumeration() => true;
}
