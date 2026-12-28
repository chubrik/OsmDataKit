namespace OsmDataKit;

using OsmDataKit.Internal;
using OsmSharp;
using System;

public sealed class RelationMemberRef
{
    public OsmGeoType Type { get; }

    public long Id { get; }

    public string? Role { get; }

    public string Url => $"https://www.openstreetmap.org/{Type.ToString().ToLower()}/{Id}";

    public RelationMemberRef(OsmGeoType type, long id, string? role)
    {
        if (id <= 0)
            throw new ArgumentOutOfRangeException(nameof(id));

        Type = type;
        Id = id;

        if (!string.IsNullOrWhiteSpace(role))
            Role = role;
    }

    public RelationMemberRef(RelationMember member)
    {
        Guard.NotNull(member, nameof(member));

        Type = member.Type;
        Id = member.Id;

        if (!string.IsNullOrWhiteSpace(member.Role))
            Role = member.Role;
    }

    public static Func<RelationMemberRef, string> StringFormatter
    {
        get;
        set => field = Guard.NotNull(value, nameof(value));
    }
    = member => member.Role + " - " + member.Type.ToString()[0] + member.Id.ToString();

    public override string ToString() => StringFormatter(this);
}
