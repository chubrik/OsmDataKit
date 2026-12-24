namespace OsmDataKit;

using OsmDataKit.Internal;
using System.Collections.Generic;
using System.Linq;

public sealed class GeoObjects
{
    public IReadOnlyList<NodeObject> Nodes { get; internal set; }
    public IReadOnlyList<WayObject> Ways { get; internal set; }
    public IReadOnlyList<RelationObject> Relations { get; internal set; }
    public IReadOnlyList<long> MissingNodeIds { get; internal set; }
    public IReadOnlyList<long> MissingWayIds { get; internal set; }
    public IReadOnlyList<long> MissingRelationIds { get; internal set; }

    internal GeoObjects(GeoContext context)
    {
        Nodes = context.Nodes.Values.ToList();
        Ways = context.Ways.Values.ToList();
        Relations = context.Relations.Values.ToList();
        MissingNodeIds = context.MissingNodeIds;
        MissingWayIds = context.MissingWayIds;
        MissingRelationIds = context.MissingRelationIds;
    }
}
