using Xunit.Sdk;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.TestUtilities;

internal static class TheoryDataInheritance
{
    internal static MethodInfo? FindNearestDataDeclaration(
        MethodInfo methodInfo
    )
    {
        var parameterTypes = methodInfo
            .GetParameters()
            .Select(static parameter => parameter.ParameterType)
            .ToArray();

        for (var type = methodInfo.DeclaringType?.BaseType; type is not null; type = type.BaseType)
        {
            var candidate = type.GetMethod(
                methodInfo.Name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly,
                binder: null,
                parameterTypes,
                modifiers: null);

            if (candidate is not null
                && candidate
                    .GetCustomAttributes<DataAttribute>(inherit: false)
                    .Any())
            {
                return candidate;
            }
        }

        return null;
    }
}
