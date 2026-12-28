namespace OsmDataKit;

using OsmDataKit.Internal;
using OsmSharp;
using System;

public sealed class RelationMemberObject
{
    public GeoObject Geo { get; }

    public OsmGeoType Type => Geo.Type;

    public long Id => Geo.Id;

    public string? Role { get; }

    public string Url => Geo.Url;

    public RelationMemberObject(GeoObject geo, string? role)
    {
        Geo = Guard.NotNull(geo);

        if (!string.IsNullOrWhiteSpace(role))
            Role = role;
    }

    public static Func<RelationMemberObject, string> StringFormatter
    {
        get;
        set => field = Guard.NotNull(value);
    }
    = member => member.Role + " - " + member.Geo.ToString();

    public override string ToString() => StringFormatter(this);
}
