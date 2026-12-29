namespace OsmDataKit;

using System.Collections.Generic;

/// <summary>
/// The result of loading complete geo objects: the top-level objects with all the others nested in them.
/// </summary>
public sealed class CompleteGeoObjects
{
    /// <summary>
    /// The nodes that are not nested in other loaded objects.
    /// </summary>
    public IReadOnlyList<NodeObject> RootNodes { get; internal set; }

    /// <summary>
    /// The ways that are not nested in other loaded objects.
    /// </summary>
    public IReadOnlyList<WayObject> RootWays { get; internal set; }

    /// <summary>
    /// The relations that are not nested in other loaded objects.
    /// </summary>
    public IReadOnlyList<RelationObject> RootRelations { get; internal set; }

    /// <summary>
    /// The IDs of the nodes not found in the file, including the nested ones.
    /// </summary>
    public IReadOnlyList<long> MissingNodeIds { get; internal set; }

    /// <summary>
    /// The IDs of the ways not found in the file, including the nested ones.
    /// </summary>
    public IReadOnlyList<long> MissingWayIds { get; internal set; }

    /// <summary>
    /// The IDs of the relations not found in the file, including the nested ones.
    /// </summary>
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
