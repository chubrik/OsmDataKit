namespace OsmDataKit;

using OsmDataKit.Internal;
using OsmSharp;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Serialization;

/// <summary>
/// A way: an ordered list of nodes.
/// </summary>
[JsonConverter(typeof(WayObjectConverter))]
public sealed class WayObject : GeoObject
{
    /// <inheritdoc/>
    public override OsmGeoType Type => OsmGeoType.Way;

    /// <summary>
    /// The loaded nodes of the way, in their order. Empty in an elementary object.
    /// </summary>
    public IReadOnlyList<NodeObject> Nodes { get; private set; } = [];

    /// <summary>
    /// The IDs of the nodes that are not loaded: all the nodes in an elementary object,
    /// and only the nodes not found in the file in a complete one.
    /// </summary>
    public IReadOnlyList<long> MissingNodeIds { get; private set; } = [];

    /// <summary>
    /// Tells whether all the nodes of the way are loaded.
    /// </summary>
    public override bool IsFullyLoaded() => MissingNodeIds.Count == 0;

    /// <summary>
    /// Creates a way with loaded nodes.
    /// </summary>
    /// <param name="id">The OSM ID of the object.</param>
    /// <param name="nodes">The nodes of the way, at least one.</param>
    /// <param name="tags">The tags of the object, or <see langword="null"/> if there are none.</param>
    public WayObject(
        long id, IReadOnlyList<NodeObject> nodes, IReadOnlyDictionary<string, string>? tags = null)
        : base(id, tags)
    {
        Guard.NotNull(nodes);
        Guard.NotEmpty(nodes.Count, nameof(nodes));

        Nodes = nodes;
    }

    /// <summary>
    /// Creates an elementary way: without loaded nodes.
    /// </summary>
    /// <param name="id">The OSM ID of the object.</param>
    /// <param name="nodeIds">The IDs of the nodes of the way.</param>
    /// <param name="tags">The tags of the object, or <see langword="null"/> if there are none.</param>
    public WayObject(
        long id, IReadOnlyList<long> nodeIds, IReadOnlyDictionary<string, string>? tags = null)
        : base(id, tags)
    {
        Guard.NotNull(nodeIds);

        MissingNodeIds = nodeIds;
    }

    /// <summary>
    /// Creates an elementary way from an OsmSharp way.
    /// </summary>
    public WayObject(Way way) : base(Guard.NotNull(way))
    {
        MissingNodeIds = way.Nodes;
    }

    internal void FillNodes(IReadOnlyList<NodeObject> nodes)
    {
        Debug.Assert(Nodes.Count == 0);

        Nodes = nodes;

        if (nodes.Count == MissingNodeIds.Count)
        {
            MissingNodeIds = [];
            return;
        }

        var missingSet = new HashSet<long>(MissingNodeIds);

        foreach (var node in nodes)
            missingSet.Remove(node.Id);

        MissingNodeIds = missingSet.ToList();
    }
}
