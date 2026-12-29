namespace OsmDataKit;

using OsmDataKit.Internal;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// The result of loading elementary geo objects: flat lists of the objects that are not linked to each other.
/// </summary>
public sealed class GeoObjects
{
    /// <summary>
    /// The loaded nodes.
    /// </summary>
    public IReadOnlyList<NodeObject> Nodes { get; internal set; }

    /// <summary>
    /// The loaded ways.
    /// </summary>
    public IReadOnlyList<WayObject> Ways { get; internal set; }

    /// <summary>
    /// The loaded relations.
    /// </summary>
    public IReadOnlyList<RelationObject> Relations { get; internal set; }

    /// <summary>
    /// The IDs of the nodes requested by ID and not found in the file.
    /// </summary>
    public IReadOnlyList<long> MissingNodeIds { get; internal set; }

    /// <summary>
    /// The IDs of the ways requested by ID and not found in the file.
    /// </summary>
    public IReadOnlyList<long> MissingWayIds { get; internal set; }

    /// <summary>
    /// The IDs of the relations requested by ID and not found in the file.
    /// </summary>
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
