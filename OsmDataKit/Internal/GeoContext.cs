namespace OsmDataKit.Internal;

using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

internal sealed class GeoContext
{
    [JsonIgnore]
    public Dictionary<long, NodeObject> Nodes { get; set; } = [];

    [JsonIgnore]
    public Dictionary<long, WayObject> Ways { get; set; } = [];

    [JsonIgnore]
    public Dictionary<long, RelationObject> Relations { get; set; } = [];

    public List<long> MissingNodeIds { get; set; } = [];
    public List<long> MissingWayIds { get; set; } = [];
    public List<long> MissingRelationIds { get; set; } = [];

    [JsonPropertyName("Nodes")]
    public NodeObject[] JsonNodes
    {
        get => Nodes.Values.ToArray();
        set => Nodes = value.ToDictionary(i => i.Id);
    }

    [JsonPropertyName("Ways")]
    public WayObject[] JsonWays
    {
        get => Ways.Values.ToArray();
        set => Ways = value.ToDictionary(i => i.Id);
    }

    [JsonPropertyName("Relations")]
    public RelationObject[] JsonRelations
    {
        get => Relations.Values.ToArray();
        set => Relations = value.ToDictionary(i => i.Id);
    }
}
