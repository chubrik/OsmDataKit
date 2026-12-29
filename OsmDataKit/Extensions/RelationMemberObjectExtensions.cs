namespace OsmDataKit;

using OsmDataKit.Internal;
using OsmSharp;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Extension methods for sequences of <see cref="RelationMemberObject"/>.
/// </summary>
public static class RelationMemberObjectExtensions
{
    /// <summary>
    /// Returns the members that are nodes.
    /// </summary>
    public static IEnumerable<NodeObject> Nodes(this IEnumerable<RelationMemberObject> members) =>
        Guard.NotNull(members).Where(i => i.Type == OsmGeoType.Node).Select(i => (NodeObject)i.Geo);

    /// <summary>
    /// Returns the members that are ways.
    /// </summary>
    public static IEnumerable<WayObject> Ways(this IEnumerable<RelationMemberObject> members) =>
        Guard.NotNull(members).Where(i => i.Type == OsmGeoType.Way).Select(i => (WayObject)i.Geo);

    /// <summary>
    /// Returns the members that are relations.
    /// </summary>
    public static IEnumerable<RelationObject> Relations(this IEnumerable<RelationMemberObject> members) =>
        Guard.NotNull(members).Where(i => i.Type == OsmGeoType.Relation).Select(i => (RelationObject)i.Geo);
}
