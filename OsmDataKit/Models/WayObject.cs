namespace OsmDataKit;

using OsmDataKit.Internal;
using OsmSharp;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Serialization;

[JsonConverter(typeof(WayObjectConverter))]
public class WayObject : GeoObject
{
    public override OsmGeoType Type => OsmGeoType.Way;

    public IReadOnlyList<NodeObject>? Nodes { get; private set; }

    public IReadOnlyList<long>? MissedNodeIds { get; private set; }

    public bool IsComplete => MissedNodeIds == null;

    public WayObject(
        long id, IReadOnlyList<NodeObject> nodes, Dictionary<string, string>? tags = null)
        : base(id, tags)
    {
        Guard.NotNull(nodes, nameof(nodes));
        Guard.NotEmpty(nodes.Count, nameof(nodes));

        Nodes = nodes;
    }

    public WayObject(
        long id, IReadOnlyList<long> nodeIds, Dictionary<string, string>? tags = null)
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
        Debug.Assert(Nodes == null);

        Nodes = nodes;

        if (nodes.Count == MissedNodeIds!.Count)
        {
            MissedNodeIds = null;
            return;
        }

        var missedSet = new HashSet<long>(MissedNodeIds);

        foreach (var node in nodes)
            missedSet.Remove(node.Id);

        MissedNodeIds = missedSet.Count > 0 ? missedSet.ToList() : null;
    }
}
