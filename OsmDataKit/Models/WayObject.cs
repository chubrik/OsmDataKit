namespace OsmDataKit;

using OsmDataKit.Internal;
using OsmSharp;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Serialization;

[JsonConverter(typeof(WayObjectConverter))]
public sealed class WayObject : GeoObject
{
    public override OsmGeoType Type => OsmGeoType.Way;

    public IReadOnlyList<NodeObject> Nodes { get; private set; } = Array.Empty<NodeObject>();

    public IReadOnlyList<long> MissingNodeIds { get; private set; } = Array.Empty<long>();

    public override bool IsFullyLoaded() => MissingNodeIds.Count == 0;

    public WayObject(
        long id, IReadOnlyList<NodeObject> nodes, IReadOnlyDictionary<string, string>? tags = null)
        : base(id, tags)
    {
        Guard.NotNull(nodes, nameof(nodes));
        Guard.NotEmpty(nodes.Count, nameof(nodes));

        Nodes = nodes;
    }

    public WayObject(
        long id, IReadOnlyList<long> nodeIds, IReadOnlyDictionary<string, string>? tags = null)
        : base(id, tags)
    {
        Guard.NotNull(nodeIds, nameof(nodeIds));

        MissingNodeIds = nodeIds;
    }

    public WayObject(Way way) : base(Guard.NotNull(way, nameof(way)))
    {
        MissingNodeIds = way.Nodes;
    }

    internal void FillNodes(IReadOnlyList<NodeObject> nodes)
    {
        Debug.Assert(Nodes.Count == 0);

        Nodes = nodes;

        if (nodes.Count == MissingNodeIds.Count)
        {
            MissingNodeIds = Array.Empty<long>();
            return;
        }

        var missingSet = new HashSet<long>(MissingNodeIds);

        foreach (var node in nodes)
            missingSet.Remove(node.Id);

        MissingNodeIds = missingSet.ToList();
    }
}
