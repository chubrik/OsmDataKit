namespace OsmDataKit;

using System.Collections.Generic;

public sealed class GeoRequest
{
    public IEnumerable<long>? NodeIds { get; set; }
    public IEnumerable<long>? WayIds { get; set; }
    public IEnumerable<long>? RelationIds { get; set; }

    public GeoRequest(
        IEnumerable<long>? nodeIds = null,
        IEnumerable<long>? wayIds = null,
        IEnumerable<long>? relationIds = null)
    {
        NodeIds = nodeIds;
        WayIds = wayIds;
        RelationIds = relationIds;
    }
}
