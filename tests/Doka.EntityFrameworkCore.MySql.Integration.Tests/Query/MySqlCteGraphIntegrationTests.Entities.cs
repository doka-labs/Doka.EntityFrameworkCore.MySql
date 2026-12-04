namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlCteGraphIntegrationTests
{
    /// <summary>Represents a vertex independently from its incoming paths, allowing real diamonds and cycles.</summary>
    private class GraphVertex
    {
        private string _note = string.Empty;

        /// <summary>Gets or sets the stable physical key.</summary>
        public int Id { get; init; }

        /// <summary>Gets or sets the tenant discriminator used by the context filter.</summary>
        public int TenantId { get; init; }

        /// <summary>Gets or sets the separately filtered navigation key.</summary>
        public int TargetId { get; init; }

        /// <summary>Gets or sets the bounded Unicode payload.</summary>
        public string Name { get; init; } = string.Empty;

        /// <summary>Gets or sets a required navigation whose own filter must survive binding.</summary>
        public GraphTarget Target { get; init; } = null!;
    }

    /// <summary>Supplies a real discriminator and derived-property mapping.</summary>
    private sealed class SpecialVertex : GraphVertex
    {
        /// <summary>Gets or sets the derived payload.</summary>
        public string Tag { get; init; } = string.Empty;
    }

    /// <summary>Stores path occurrences separately, including repeated edges when deliberately seeded.</summary>
    private sealed class GraphEdge
    {
        /// <summary>Gets or sets the edge identity.</summary>
        public int Id { get; init; }

        /// <summary>Gets or sets the previous-iteration vertex.</summary>
        public int ParentId { get; init; }

        /// <summary>Gets or sets the next vertex.</summary>
        public int ChildId { get; init; }

        /// <summary>Gets or sets the independently filtered edge tenant.</summary>
        public int TenantId { get; init; }
    }

    /// <summary>Provides visibility filtering independent from a vertex's tenant.</summary>
    private sealed class GraphTarget
    {
        /// <summary>Gets or sets the physical key.</summary>
        public int Id { get; init; }

        /// <summary>Gets or sets the navigation filter discriminator.</summary>
        public bool IsVisible { get; init; }

        /// <summary>Gets or sets the projected target value.</summary>
        public string Name { get; init; } = string.Empty;

        /// <summary>Gets related vertices when a collection rejoin is explicitly requested.</summary>
        public ICollection<GraphVertex> Vertices { get; init; } = [];
    }

    /// <summary>Represents an application value whose store representation requires its real converter.</summary>
    /// <param name="Value">The converted text.</param>
    private readonly record struct GraphCode(string Value);

    /// <summary>Supplies enum conversion independently of the custom value converter.</summary>
    private enum GraphState
    {
        Ready,
        Done,
    }

    /// <summary>Contains exact native facets for ordinary and recursive readback.</summary>
    private sealed class GraphFacet
    {
        /// <summary>Gets or sets the physical identity.</summary>
        public int Id { get; init; }

        /// <summary>Gets or sets the binary GUID.</summary>
        public Guid BinaryId { get; init; }

        /// <summary>Gets or sets the character GUID.</summary>
        public Guid CharId { get; init; }

        /// <summary>Gets or sets native MariaDB UUID, or the explicitly qualified MySQL character counterpart.</summary>
        public Guid NativeId { get; init; }

        /// <summary>Gets or sets a genuinely nullable GUID.</summary>
        public Guid? OptionalId { get; init; }

        /// <summary>Gets or sets the nullable exact decimal.</summary>
        public decimal? Amount { get; init; }

        /// <summary>Gets or sets the fractional temporal value.</summary>
        public DateTime Moment { get; init; }

        /// <summary>Gets or sets the nullable scalar.</summary>
        public int? OptionalNumber { get; init; }

        /// <summary>Gets or sets a string-converted enum.</summary>
        public GraphState State { get; init; }

        /// <summary>Gets or sets a custom converted application value.</summary>
        public GraphCode Code { get; init; }

        /// <summary>Gets or sets a Unicode comparison payload.</summary>
        public string Label { get; init; } = string.Empty;
    }

    /// <summary>Provides the same VARCHAR declaration in a genuinely different physical charset.</summary>
    private sealed class GraphLatinRow
    {
        /// <summary>Gets or sets the physical key.</summary>
        public int Id { get; init; }

        /// <summary>Gets or sets the native latin1 payload.</summary>
        public string Value { get; init; } = string.Empty;
    }
}
