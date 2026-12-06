using Xunit.Sdk;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.TestUtilities;

/// <summary>
/// Marks a provider override whose direct data rows replace, rather than combine with, inherited
/// rows. When no direct rows exist, the nearest base declaration supplies the rows. This keeps
/// metadata-only overrides concise without producing duplicate test IDs.
/// </summary>
[XunitTestCaseDiscoverer(
    "Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.TestUtilities."
    + "DirectTheoryDiscoverer",
    "Doka.EntityFrameworkCore.MySql.Functional.Tests")]
[AttributeUsage(AttributeTargets.Method)]
public sealed class DirectTheoryAttribute : TheoryAttribute;
