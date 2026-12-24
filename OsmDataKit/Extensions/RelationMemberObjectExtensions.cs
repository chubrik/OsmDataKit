namespace OsmDataKit;

using OsmDataKit.Internal;
using OsmSharp;
using System.Collections.Generic;
using System.Linq;

public static class RelationMemberObjectExtensions
{
    public static IEnumerable<NodeObject> Nodes(this IEnumerable<RelationMemberObject> members) =>
        Guard.NotNull(members, nameof(members)).Where(i => i.Type == OsmGeoType.Node).Select(i => (NodeObject)i.Geo);

    public static IEnumerable<WayObject> Ways(this IEnumerable<RelationMemberObject> members) =>
        Guard.NotNull(members, nameof(members)).Where(i => i.Type == OsmGeoType.Way).Select(i => (WayObject)i.Geo);

    public static IEnumerable<RelationObject> Relations(this IEnumerable<RelationMemberObject> members) =>
        Guard.NotNull(members, nameof(members)).Where(i => i.Type == OsmGeoType.Relation).Select(i => (RelationObject)i.Geo);
}
