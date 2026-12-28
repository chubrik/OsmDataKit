namespace OsmDataKit.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using OsmSharp;
using System.IO;
using System.Linq;

[TestClass]
public class MissingIdsTests
{
    private static readonly OsmLoader _loader = new();

    private static readonly Node _node = new() { Id = 1, Latitude = 1, Longitude = 1 };
    private static readonly Way _way = new() { Id = 10, Nodes = [1] };

    [TestMethod]
    public void MissingNodeIsReportedWhenFileHasOnlyNodes() =>
        AssertMissing([_node], nodeIds: [1, 99], wayIds: null, relationIds: null);

    [TestMethod]
    public void MissingWayIsReportedWhenFileHasNoRelations() =>
        AssertMissing([_node, _way], nodeIds: null, wayIds: [10, 99], relationIds: null);

    [TestMethod]
    public void AllMissingAreReportedWhenFileHasNoRelations() =>
        AssertMissing(
            [_node, _way],
            nodeIds: [1, 99], wayIds: [10, 99], relationIds: [99]);

    [TestMethod]
    public void MissingNodeIsReportedWhenWaysAreSkipped() =>
        AssertMissing(
            [_node, _way],
            nodeIds: [1, 99], wayIds: null, relationIds: [99]);

    private static void AssertMissing(OsmGeo[] source, long[]? nodeIds, long[]? wayIds, long[]? relationIds)
    {
        var pbfPath = SyntheticPbf.Create(source);

        try
        {
            var geos = _loader.LoadObjects(pbfPath, new GeoRequest(nodeIds, wayIds, relationIds));

            Assert.AreEqual(nodeIds != null ? 1 : 0, geos.Nodes.Count);
            Assert.AreEqual(wayIds != null ? 1 : 0, geos.Ways.Count);
            CollectionAssert.AreEqual(ExpectedMissing(nodeIds), geos.MissingNodeIds.ToArray());
            CollectionAssert.AreEqual(ExpectedMissing(wayIds), geos.MissingWayIds.ToArray());
            CollectionAssert.AreEqual(ExpectedMissing(relationIds), geos.MissingRelationIds.ToArray());
        }
        finally
        {
            File.Delete(pbfPath);
        }
    }

    private static long[] ExpectedMissing(long[]? ids) => ids != null ? [99] : [];
}
