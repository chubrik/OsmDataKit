namespace OsmDataKit;

using OsmDataKit.Internal;
using OsmSharp;
using System;

/// <summary>
/// A reference to a member of a relation that is not loaded.
/// </summary>
public sealed class RelationMemberRef
{
    /// <summary>
    /// The type of the member.
    /// </summary>
    public OsmGeoType Type { get; }

    /// <summary>
    /// The OSM ID of the member.
    /// </summary>
    public long Id { get; }

    /// <summary>
    /// The role of the member in the relation, or <see langword="null"/> if there is none.
    /// </summary>
    public string? Role { get; }

    /// <summary>
    /// The address of the member on openstreetmap.org.
    /// </summary>
    public string Url => $"https://www.openstreetmap.org/{Type.ToString().ToLowerInvariant()}/{Id}";

    /// <summary>
    /// Creates a reference to a member of a relation.
    /// </summary>
    /// <param name="type">The type of the member.</param>
    /// <param name="id">The OSM ID of the member.</param>
    /// <param name="role">The role of the member. An empty value becomes <see langword="null"/>.</param>
    public RelationMemberRef(OsmGeoType type, long id, string? role)
    {
        if (id <= 0)
            throw new ArgumentOutOfRangeException(nameof(id));

        Type = type;
        Id = id;

        if (!string.IsNullOrWhiteSpace(role))
            Role = role;
    }

    /// <summary>
    /// Creates a reference from an OsmSharp relation member.
    /// </summary>
    public RelationMemberRef(RelationMember member)
    {
        Guard.NotNull(member);

        Type = member.Type;
        Id = member.Id;

        if (!string.IsNullOrWhiteSpace(member.Role))
            Role = member.Role;
    }

    /// <summary>
    /// The function used by <see cref="ToString"/>. By default, it returns the role, the first letter of the type
    /// and the ID: "outer - W4071225".
    /// </summary>
    public static Func<RelationMemberRef, string> StringFormatter
    {
        get;
        set => field = Guard.NotNull(value);
    }
    = member => member.Role + " - " + member.Type.ToString()[0] + member.Id.ToString();

    /// <inheritdoc/>
    public override string ToString() => StringFormatter(this);
}
