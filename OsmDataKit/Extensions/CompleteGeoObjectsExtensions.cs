namespace OsmDataKit;

using OsmDataKit.Internal;
using System.Collections.Generic;
using System.Linq;

public static class CompleteGeoObjectsExtensions
{
    public static IEnumerable<GeoObject> RootObjects(this CompleteGeoObjects completeGeos)
    {
        Guard.NotNull(completeGeos, nameof(completeGeos));

        return (completeGeos.RootNodes as IEnumerable<GeoObject>)
            .Concat(completeGeos.RootWays)
            .Concat(completeGeos.RootRelations);
    }

    public static IEnumerable<NodeObject> AllNodes(this CompleteGeoObjects completeGeos)
    {
        Guard.NotNull(completeGeos, nameof(completeGeos));

        return completeGeos.RootNodes
                           .Concat(completeGeos.AllWays().SelectMany(i => i.Nodes))
                           .Concat(completeGeos.AllRelations().SelectMany(i => i.AllChildNodes()))
                           .Distinct();
    }

    public static IEnumerable<WayObject> AllWays(this CompleteGeoObjects completeGeos)
    {
        Guard.NotNull(completeGeos, nameof(completeGeos));

        return completeGeos.RootWays
                           .Concat(completeGeos.AllRelations().SelectMany(i => i.AllChildWays()))
                           .Distinct();
    }

    public static IEnumerable<RelationObject> AllRelations(this CompleteGeoObjects completeGeos)
    {
        Guard.NotNull(completeGeos, nameof(completeGeos));

        return completeGeos.RootRelations
                           .Concat(completeGeos.RootRelations.SelectMany(i => i.AllChildRelations()))
                           .Distinct();
    }

    public static IEnumerable<GeoObject> AllObjects(this CompleteGeoObjects completeGeos)
    {
        Guard.NotNull(completeGeos, nameof(completeGeos));

        return (completeGeos.AllNodes() as IEnumerable<GeoObject>)
            .Concat(completeGeos.AllWays())
            .Concat(completeGeos.AllRelations());
    }
}
