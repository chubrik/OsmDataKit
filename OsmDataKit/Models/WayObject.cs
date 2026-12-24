namespace OsmDataKit;

using OsmDataKit.Internal;
using OsmSharp;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Serialization;

[JsonConverter(typeof(WayObjectConverter))]
public class WayObject : GeoObject
{
    public override OsmGeoType Type => OsmGeoType.Way;

    public IReadOnlyList<NodeObject> Nodes { get; private set; } = Array.Empty<NodeObject>();

    public IReadOnlyList<long> MissedNodeIds { get; private set; } = Array.Empty<long>();

    public bool IsComplete => MissedNodeIds.Count == 0;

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

        MissedNodeIds = nodeIds;
    }

    public WayObject(Way way) : base(Guard.NotNull(way, nameof(way)))
    {
        MissedNodeIds = way.Nodes;
    }

    internal void FillNodes(IReadOnlyList<NodeObject> nodes)
    {
        Debug.Assert(Nodes.Count == 0);

        Nodes = nodes;

        if (nodes.Count == MissedNodeIds.Count)
        {
            MissedNodeIds = Array.Empty<long>();
            return;
        }

        var missedSet = new HashSet<long>(MissedNodeIds);

        foreach (var node in nodes)
            missedSet.Remove(node.Id);

        MissedNodeIds = missedSet.ToList();
    }
}
