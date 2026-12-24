namespace OsmDataKit;

using OsmDataKit.Internal;
using OsmSharp;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Serialization;

[JsonConverter(typeof(RelationObjectConverter))]
public class RelationObject : GeoObject
{
    public override OsmGeoType Type => OsmGeoType.Relation;

    public IReadOnlyList<RelationMemberObject> Members { get; private set; } = Array.Empty<RelationMemberObject>();

    public IReadOnlyList<RelationMemberInfo> MissingMembers { get; private set; } = Array.Empty<RelationMemberInfo>();

    public override bool IsFullyLoaded() =>
        this.SelfAndDescendants()
            .All(i => i.MissingMembers.Count == 0 && i.Members.Ways().All(j => j.IsFullyLoaded()));

    public RelationObject(
        long id, IReadOnlyList<RelationMemberObject> members, IReadOnlyDictionary<string, string>? tags = null)
        : base(id, tags)
    {
        Guard.NotNull(members, nameof(members));
        Guard.NotEmpty(members.Count, nameof(members));

        Members = members;
    }

    public RelationObject(
        long id, IReadOnlyList<RelationMemberInfo> memberInfos, IReadOnlyDictionary<string, string>? tags = null)
        : base(id, tags)
    {
        Guard.NotNull(memberInfos, nameof(memberInfos));

        MissingMembers = memberInfos;
    }

    public RelationObject(Relation relation) : base(Guard.NotNull(relation, nameof(relation)))
    {
        MissingMembers = relation.Members.Select(i => new RelationMemberInfo(i)).ToList();
    }

    internal void FillMembers(IReadOnlyList<RelationMemberObject> members)
    {
        Debug.Assert(Members.Count == 0);

        Members = members;

        if (members.Count == MissingMembers.Count)
        {
            MissingMembers = Array.Empty<RelationMemberInfo>();
            return;
        }

        var missingDict = new Dictionary<(string? role, OsmGeoType type, long id), RelationMemberInfo>(members.Count);

        foreach (var missingMember in MissingMembers)
            if (!missingDict.ContainsKey((missingMember.Role, missingMember.Type, missingMember.Id)))
                missingDict.Add((missingMember.Role, missingMember.Type, missingMember.Id), missingMember);

        foreach (var member in members)
            missingDict.Remove((member.Role, member.Type, member.Id));

        MissingMembers = missingDict.Values.ToList();
    }
}
