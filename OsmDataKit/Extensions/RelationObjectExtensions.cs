namespace OsmDataKit;

using OsmDataKit.Internal;
using System;
using System.Collections.Generic;
using System.Linq;

public static class RelationObjectExtensions
{
    public static IEnumerable<NodeObject> AllChildNodes(this RelationObject relation)
    {
        Guard.NotNull(relation, nameof(relation));

        if (relation.Members == null)
            throw new InvalidOperationException();

        return relation.SelfAndDescendants()
                       .SelectMany(i => i.Members!.Nodes().Concat(i.Members!.Ways().SelectMany(j => j.Nodes!)))
                       .Distinct();
    }

    public static IEnumerable<WayObject> AllChildWays(this RelationObject relation)
    {
        Guard.NotNull(relation, nameof(relation));

        if (relation.Members == null)
            throw new InvalidOperationException();

        return relation.SelfAndDescendants()
                       .SelectMany(i => i.Members!.Ways())
                       .Distinct();
    }

    public static IEnumerable<RelationObject> AllChildRelations(this RelationObject relation)
    {
        Guard.NotNull(relation, nameof(relation));

        if (relation.Members == null)
            throw new InvalidOperationException();

        return relation.SelfAndDescendants()
                       .SelectMany(i => i.Members!.Relations())
                       .Where(i => i != relation)
                       .Distinct();
    }

    public static bool IsComplete(this RelationObject relation) =>
        Guard.NotNull(relation, nameof(relation))
             .SelfAndDescendants()
             .All(i => i.MissedMembers == null && i.Members!.Ways().All(j => j.IsComplete));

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

            if (relation.Members == null)
                throw new InvalidOperationException();

            foreach (var child in relation.Members.Relations().Reverse())
                stack.Push(child);
        }
    }
}
