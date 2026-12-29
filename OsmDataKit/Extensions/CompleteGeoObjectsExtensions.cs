namespace OsmDataKit;

using OsmDataKit.Internal;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Extension methods for <see cref="CompleteGeoObjects"/>.
/// </summary>
public static class CompleteGeoObjectsExtensions
{
    /// <summary>
    /// Returns the root nodes, ways and relations as one sequence.
    /// </summary>
    public static IEnumerable<GeoObject> RootObjects(this CompleteGeoObjects completeGeos)
    {
        Guard.NotNull(completeGeos);

        return (completeGeos.RootNodes as IEnumerable<GeoObject>)
            .Concat(completeGeos.RootWays)
            .Concat(completeGeos.RootRelations);
    }

    /// <summary>
    /// Returns all the nodes, including the nested ones, each of them once.
    /// </summary>
    public static IEnumerable<NodeObject> AllNodes(this CompleteGeoObjects completeGeos)
    {
        Guard.NotNull(completeGeos);

        return completeGeos.RootNodes
                           .Concat(completeGeos.AllWays().SelectMany(i => i.Nodes))
                           .Concat(completeGeos.AllRelations().SelectMany(i => i.AllChildNodes()))
                           .Distinct();
    }

    /// <summary>
    /// Returns all the ways, including the nested ones, each of them once.
    /// </summary>
    public static IEnumerable<WayObject> AllWays(this CompleteGeoObjects completeGeos)
    {
        Guard.NotNull(completeGeos);

        return completeGeos.RootWays
                           .Concat(completeGeos.AllRelations().SelectMany(i => i.AllChildWays()))
                           .Distinct();
    }

    /// <summary>
    /// Returns all the relations, including the nested ones, each of them once.
    /// </summary>
    public static IEnumerable<RelationObject> AllRelations(this CompleteGeoObjects completeGeos)
    {
        Guard.NotNull(completeGeos);

        return completeGeos.RootRelations
                           .Concat(completeGeos.RootRelations.SelectMany(i => i.AllChildRelations()))
                           .Distinct();
    }

    /// <summary>
    /// Returns all the nodes, ways and relations, including the nested ones, each of them once.
    /// </summary>
    public static IEnumerable<GeoObject> AllObjects(this CompleteGeoObjects completeGeos)
    {
        Guard.NotNull(completeGeos);

        return (completeGeos.AllNodes() as IEnumerable<GeoObject>)
            .Concat(completeGeos.AllWays())
            .Concat(completeGeos.AllRelations());
    }
}
