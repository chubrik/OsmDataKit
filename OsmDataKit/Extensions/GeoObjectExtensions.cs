namespace OsmDataKit;

using OsmDataKit.Internal;
using System;
using System.Linq;

/// <summary>
/// Extension methods for <see cref="GeoObject"/>.
/// </summary>
public static class GeoObjectExtensions
{
    /// <summary>
    /// Returns the location of a node, or the center of the bounding box
    /// of all the loaded nodes of a way or a relation.
    /// </summary>
    /// <exception cref="ArgumentException">The object has no loaded nodes.</exception>
    public static Location CenterLocation(this GeoObject geo) =>
        Guard.NotNull(geo) switch
        {
            NodeObject node => node.Location,
            WayObject way => way.Nodes.Select(i => i.Location).CenterLocation(),
            RelationObject relation => relation.AllChildNodes().Select(i => i.Location).CenterLocation(),
            _ => throw new InvalidOperationException(),
        };
}
