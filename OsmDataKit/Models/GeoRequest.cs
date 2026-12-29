namespace OsmDataKit;

using System.Collections.Generic;

/// <summary>
/// The IDs of the geo objects to load.
/// </summary>
public sealed class GeoRequest
{
    /// <summary>
    /// The IDs of the nodes to load, or <see langword="null"/> if there are none.
    /// </summary>
    public IEnumerable<long>? NodeIds { get; set; }

    /// <summary>
    /// The IDs of the ways to load, or <see langword="null"/> if there are none.
    /// </summary>
    public IEnumerable<long>? WayIds { get; set; }

    /// <summary>
    /// The IDs of the relations to load, or <see langword="null"/> if there are none.
    /// </summary>
    public IEnumerable<long>? RelationIds { get; set; }

    /// <summary>
    /// Creates a request.
    /// </summary>
    /// <param name="nodeIds">The IDs of the nodes to load.</param>
    /// <param name="wayIds">The IDs of the ways to load.</param>
    /// <param name="relationIds">The IDs of the relations to load.</param>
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
