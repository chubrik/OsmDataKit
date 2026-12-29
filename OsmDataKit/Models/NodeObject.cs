namespace OsmDataKit;

using OsmDataKit.Internal;
using OsmSharp;
using System.Collections.Generic;
using System.Text.Json.Serialization;

/// <summary>
/// A node: a point with coordinates.
/// </summary>
[JsonConverter(typeof(NodeObjectConverter))]
public sealed class NodeObject : GeoObject
{
    /// <inheritdoc/>
    public override OsmGeoType Type => OsmGeoType.Node;

    /// <summary>
    /// The coordinates of the node.
    /// </summary>
    public Location Location { get; }

    /// <summary>
    /// The latitude in degrees.
    /// </summary>
    public double Latitude => Location.Latitude;

    /// <summary>
    /// The longitude in degrees.
    /// </summary>
    public double Longitude => Location.Longitude;

    /// <summary>
    /// Always <see langword="true"/>: a node has no nested objects.
    /// </summary>
    public override bool IsFullyLoaded() => true;

    /// <summary>
    /// Creates a node.
    /// </summary>
    /// <param name="id">The OSM ID of the object.</param>
    /// <param name="latitude">The latitude in degrees, from -90 to 90.</param>
    /// <param name="longitude">The longitude in degrees, from -180 to 180.</param>
    /// <param name="tags">The tags of the object, or <see langword="null"/> if there are none.</param>
    public NodeObject(
        long id, double latitude, double longitude, IReadOnlyDictionary<string, string>? tags = null)
        : base(id, tags)
    {
        Location = new Location(latitude, longitude);
    }

    /// <summary>
    /// Creates a node.
    /// </summary>
    /// <param name="id">The OSM ID of the object.</param>
    /// <param name="location">The coordinates of the node.</param>
    /// <param name="tags">The tags of the object, or <see langword="null"/> if there are none.</param>
    public NodeObject(
        long id, Location location, IReadOnlyDictionary<string, string>? tags = null)
        : base(id, tags)
    {
        Location = location;
    }

    /// <summary>
    /// Creates a node from an OsmSharp node.
    /// </summary>
    public NodeObject(Node node) : base(Guard.NotNull(node))
    {
        Location = new Location(node.Latitude!.Value, node.Longitude!.Value);
    }
}
