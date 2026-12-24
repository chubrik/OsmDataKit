namespace OsmDataKit;

using OsmDataKit.Internal;
using System;
using System.Linq;

public static class GeoObjectExtensions
{
    public static Location CenterLocation(this GeoObject geo) =>
        Guard.NotNull(geo, nameof(geo)) switch
        {
            NodeObject node => node.Location,
            WayObject way => way.Nodes.Select(i => i.Location).CenterLocation(),
            RelationObject relation => relation.AllChildNodes().Select(i => i.Location).CenterLocation(),
            _ => throw new InvalidOperationException(),
        };
}
