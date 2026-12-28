namespace OsmDataKit;

using OsmDataKit.Internal;
using OsmSharp;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Serialization;

[JsonConverter(typeof(RelationObjectConverter))]
public sealed class RelationObject : GeoObject
{
    public override OsmGeoType Type => OsmGeoType.Relation;

    public IReadOnlyList<RelationMemberObject> Members { get; private set; } = [];

    public IReadOnlyList<RelationMemberRef> MissingMembers { get; private set; } = [];

    public override bool IsFullyLoaded() =>
        this.SelfAndDescendants()
            .All(i => i.MissingMembers.Count == 0 && i.Members.Ways().All(j => j.IsFullyLoaded()));

    public RelationObject(
        long id, IReadOnlyList<RelationMemberObject> members, IReadOnlyDictionary<string, string>? tags = null)
        : base(id, tags)
    {
        Guard.NotNull(members);
        Guard.NotEmpty(members.Count, nameof(members));

        Members = members;
    }

    public RelationObject(
        long id, IReadOnlyList<RelationMemberRef> memberRefs, IReadOnlyDictionary<string, string>? tags = null)
        : base(id, tags)
    {
        Guard.NotNull(memberRefs);

        MissingMembers = memberRefs;
    }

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
