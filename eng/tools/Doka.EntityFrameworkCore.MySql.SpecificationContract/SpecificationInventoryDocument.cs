namespace Doka.EntityFrameworkCore.MySql.SpecificationContract;

internal sealed record SpecificationInventoryDocument(
    int SchemaVersion,
    string EfCoreVersion,
    string RetrievedAt,
    AssemblyIdentity CoreAssembly,
    AssemblyIdentity RelationalAssembly,
    IReadOnlyList<string> TestMethods,
    IReadOnlyList<SpecificationBaseDescriptor> BaseClasses
);
