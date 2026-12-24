namespace OsmDataKit;

using System.Collections.Generic;

public sealed class CompleteGeoObjects
{
    public IReadOnlyList<NodeObject> RootNodes { get; internal set; }
    public IReadOnlyList<WayObject> RootWays { get; internal set; }
    public IReadOnlyList<RelationObject> RootRelations { get; internal set; }
    public IReadOnlyList<long> MissingNodeIds { get; internal set; }
    public IReadOnlyList<long> MissingWayIds { get; internal set; }
    public IReadOnlyList<long> MissingRelationIds { get; internal set; }

    internal CompleteGeoObjects(
        IReadOnlyList<NodeObject> rootNodes,
        IReadOnlyList<WayObject> rootWays,
        IReadOnlyList<RelationObject> rootRelations,
        IReadOnlyList<long> missingNodeIds,
        IReadOnlyList<long> missingWayIds,
        IReadOnlyList<long> missingRelationIds)
    {
        RootNodes = rootNodes;
        RootWays = rootWays;
        RootRelations = rootRelations;
        MissingNodeIds = missingNodeIds;
        MissingWayIds = missingWayIds;
        MissingRelationIds = missingRelationIds;
    }
}
