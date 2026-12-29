namespace OsmDataKit;

using OsmDataKit.Internal;
using OsmSharp;
using System;

/// <summary>
/// A loaded member of a relation.
/// </summary>
public sealed class RelationMemberObject
{
    /// <summary>
    /// The member itself: a node, a way or a relation.
    /// </summary>
    public GeoObject Geo { get; }

    /// <summary>
    /// The type of the member.
    /// </summary>
    public OsmGeoType Type => Geo.Type;

    /// <summary>
    /// The OSM ID of the member.
    /// </summary>
    public long Id => Geo.Id;

    /// <summary>
    /// The role of the member in the relation, or <see langword="null"/> if there is none.
    /// </summary>
    public string? Role { get; }

    /// <summary>
    /// The address of the member on openstreetmap.org.
    /// </summary>
    public string Url => Geo.Url;

    /// <summary>
    /// Creates a member of a relation.
    /// </summary>
    /// <param name="geo">The member itself: a node, a way or a relation.</param>
    /// <param name="role">The role of the member. An empty value becomes <see langword="null"/>.</param>
    public RelationMemberObject(GeoObject geo, string? role)
    {
        Geo = Guard.NotNull(geo);

        if (!string.IsNullOrWhiteSpace(role))
            Role = role;
    }

    /// <summary>
    /// The function used by <see cref="ToString"/>. By default, it returns the role and the member: "outer - W4071225".
    /// </summary>
    public static Func<RelationMemberObject, string> StringFormatter
    {
        get;
        set => field = Guard.NotNull(value);
    }
    = member => member.Role + " - " + member.Geo.ToString();

    /// <inheritdoc/>
    public override string ToString() => StringFormatter(this);
}
