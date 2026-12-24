namespace OsmDataKit;

using OsmDataKit.Internal;
using OsmSharp;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Serialization;

[JsonConverter(typeof(RelationObjectConverter))]
public class RelationObject : GeoObject
{
    public override OsmGeoType Type => OsmGeoType.Relation;

    public IReadOnlyList<RelationMemberObject>? Members { get; private set; }

    public IReadOnlyList<RelationMemberInfo>? MissedMembers { get; private set; }

    public RelationObject(
        long id, IReadOnlyList<RelationMemberObject> members, Dictionary<string, string>? tags = null)
        : base(id, tags)
    {
        Guard.NotNull(members, nameof(members));
        Guard.NotEmpty(members.Count, nameof(members));

        Members = members;
    }

    public RelationObject(
        long id, IReadOnlyList<RelationMemberInfo> memberInfos, Dictionary<string, string>? tags = null)
        : base(id, tags)
    {
        Guard.NotNull(memberInfos, nameof(memberInfos));

        MissedMembers = memberInfos;
    }

    public RelationObject(Relation relation) : base(Guard.NotNull(relation, nameof(relation)))
    {
        MissedMembers = relation.Members.Select(i => new RelationMemberInfo(i)).ToList();
    }

    internal void FillMembers(IReadOnlyList<RelationMemberObject> members)
    {
        Debug.Assert(Members == null);

        Members = members;

        if (members.Count == MissedMembers!.Count)
        {
            MissedMembers = null;
            return;
        }

        var missedDict = new Dictionary<(string? role, OsmGeoType type, long id), RelationMemberInfo>(members.Count);

        foreach (var missedMember in MissedMembers)
            if (!missedDict.ContainsKey((missedMember.Role, missedMember.Type, missedMember.Id)))
                missedDict.Add((missedMember.Role, missedMember.Type, missedMember.Id), missedMember);

        foreach (var member in members)
            missedDict.Remove((member.Role, member.Type, member.Id));

        MissedMembers = missedDict.Count > 0 ? missedDict.Values.ToList() : null;
    }
}
