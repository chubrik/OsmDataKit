namespace OsmDataKit;

using OsmDataKit.Internal;
using OsmSharp;
using System;

public class RelationMemberObject
{
    public GeoObject Geo { get; }

    public string? Role { get; }

    public OsmGeoType Type => Geo.Type;

    public long Id => Geo.Id;

    public string Url => Geo.Url;

    public RelationMemberObject(GeoObject geo, string? role)
    {
        Geo = Guard.NotNull(geo, nameof(geo));
        Role = role;
    }

    public static Func<RelationMemberObject, string> StringFormatter
    {
        get;
        set => field = Guard.NotNull(value, nameof(value));
    }
    = member => member.Role + " - " + member.Geo.ToString();

    public override string ToString() => StringFormatter(this);
}
