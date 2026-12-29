namespace OsmDataKit;

using OsmDataKit.Internal;
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Extension methods for <see cref="RelationObject"/>.
/// </summary>
public static class RelationObjectExtensions
{
    /// <summary>
    /// Returns all the nodes nested in the relation at any depth,
    /// including the nodes of its ways, each of them once.
    /// </summary>
    public static IEnumerable<NodeObject> AllChildNodes(this RelationObject relation)
    {
        Guard.NotNull(relation);

        return relation.SelfAndDescendants()
                       .SelectMany(i => i.Members.Nodes().Concat(i.Members.Ways().SelectMany(j => j.Nodes)))
                       .Distinct();
    }

    /// <summary>
    /// Returns all the ways nested in the relation at any depth, each of them once.
    /// </summary>
    public static IEnumerable<WayObject> AllChildWays(this RelationObject relation)
    {
        Guard.NotNull(relation);

        return relation.SelfAndDescendants()
                       .SelectMany(i => i.Members.Ways())
                       .Distinct();
    }

    /// <summary>
    /// Returns all the relations nested in the relation at any depth, each of them once.
    /// </summary>
    public static IEnumerable<RelationObject> AllChildRelations(this RelationObject relation)
    {
        Guard.NotNull(relation);

        return relation.SelfAndDescendants()
                       .SelectMany(i => i.Members.Relations())
                       .Where(i => i != relation)
                       .Distinct();
    }

    internal static IEnumerable<RelationObject> SelfAndDescendants(this RelationObject relation) =>
        new[] { relation }.SelfAndDescendants();

    // OSM relations can be cyclic, so each one must be visited only once
    internal static IEnumerable<RelationObject> SelfAndDescendants(this IEnumerable<RelationObject> relations)
    {
        var visited = new HashSet<RelationObject>();
        var stack = new Stack<RelationObject>(relations.Reverse());

        while (stack.Count > 0)
        {
            var relation = stack.Pop();

            if (!visited.Add(relation))
                continue;

            yield return relation;

            foreach (var child in relation.Members.Relations().Reverse())
                stack.Push(child);
        }
    }
}
