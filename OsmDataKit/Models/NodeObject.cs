namespace OsmDataKit;

using OsmDataKit.Internal;
using OsmSharp;
using System.Collections.Generic;
using System.Text.Json.Serialization;

[JsonConverter(typeof(NodeObjectConverter))]
public class NodeObject : GeoObject
{
    public override OsmGeoType Type => OsmGeoType.Node;

    public Location Location { get; }

    public float Latitude => Location.Latitude;

    public float Longitude => Location.Longitude;

    public override bool IsFullyLoaded() => true;

    public NodeObject(
        long id, double latitude, double longitude, IReadOnlyDictionary<string, string>? tags = null)
        : base(id, tags)
    {
        Location = new Location(latitude, longitude);
    }

    public NodeObject(
        long id, float latitude, float longitude, IReadOnlyDictionary<string, string>? tags = null)
        : base(id, tags)
    {
        Location = new Location(latitude, longitude);
    }

    public NodeObject(
        long id, Location location, IReadOnlyDictionary<string, string>? tags = null)
        : base(id, tags)
    {
        Location = location;
    }

    public NodeObject(Node node) : base(Guard.NotNull(node, nameof(node)))
    {
        Location = new Location(node.Latitude!.Value, node.Longitude!.Value);
    }
}
