namespace OsmDataKit;

using OsmDataKit.Internal;
using OsmSharp;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Serialization;

/// <summary>
/// A relation: a list of nodes, ways and other relations with their roles.
/// </summary>
[JsonConverter(typeof(RelationObjectConverter))]
public sealed class RelationObject : GeoObject
{
    /// <inheritdoc/>
    public override OsmGeoType Type => OsmGeoType.Relation;

    /// <summary>
    /// The loaded members of the relation, in their order. Empty in an elementary object.
    /// </summary>
    public IReadOnlyList<RelationMemberObject> Members { get; private set; } = [];

    /// <summary>
    /// The members that are not loaded: all the members in an elementary object,
    /// and only the members not found in the file in a complete one.
    /// </summary>
    public IReadOnlyList<RelationMemberRef> MissingMembers { get; private set; } = [];

    /// <summary>
    /// Tells whether all the members of the relation and all their nested objects are loaded.
    /// </summary>
    public override bool IsFullyLoaded() =>
        this.SelfAndDescendants()
            .All(i => i.MissingMembers.Count == 0 && i.Members.Ways().All(j => j.IsFullyLoaded()));

    /// <summary>
    /// Creates a relation with loaded members.
    /// </summary>
    /// <param name="id">The OSM ID of the object.</param>
    /// <param name="members">The members of the relation, at least one.</param>
    /// <param name="tags">The tags of the object, or <see langword="null"/> if there are none.</param>
    public RelationObject(
        long id, IReadOnlyList<RelationMemberObject> members, IReadOnlyDictionary<string, string>? tags = null)
        : base(id, tags)
    {
        Guard.NotNull(members);
        Guard.NotEmpty(members.Count, nameof(members));

        Members = members;
    }

    /// <summary>
    /// Creates an elementary relation: without loaded members.
    /// </summary>
    /// <param name="id">The OSM ID of the object.</param>
    /// <param name="memberRefs">The references to the members of the relation.</param>
    /// <param name="tags">The tags of the object, or <see langword="null"/> if there are none.</param>
    public RelationObject(
        long id, IReadOnlyList<RelationMemberRef> memberRefs, IReadOnlyDictionary<string, string>? tags = null)
        : base(id, tags)
    {
        Guard.NotNull(memberRefs);

        MissingMembers = memberRefs;
    }

    /// <summary>
    /// Creates an elementary relation from an OsmSharp relation.
    /// </summary>
    public RelationObject(Relation relation) : base(Guard.NotNull(relation))
    {
        MissingMembers = relation.Members.Select(i => new RelationMemberRef(i)).ToList();
    }

    internal void FillMembers(IReadOnlyList<RelationMemberObject> members)
    {
        Debug.Assert(Members.Count == 0);

        Members = members;

        if (members.Count == MissingMembers.Count)
        {
            MissingMembers = [];
            return;
        }

        var missingDict = new Dictionary<(string? role, OsmGeoType type, long id), RelationMemberRef>(members.Count);

        foreach (var missingMember in MissingMembers)
            if (!missingDict.ContainsKey((missingMember.Role, missingMember.Type, missingMember.Id)))
                missingDict.Add((missingMember.Role, missingMember.Type, missingMember.Id), missingMember);

        foreach (var member in members)
            missingDict.Remove((member.Role, member.Type, member.Id));

        MissingMembers = missingDict.Values.ToList();
    }
}
