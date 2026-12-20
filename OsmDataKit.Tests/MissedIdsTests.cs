namespace OsmDataKit.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using OsmSharp;
using System.IO;
using System.Linq;

[TestClass]
public class MissedIdsTests
{
    private static readonly Node _node = new() { Id = 1, Latitude = 1, Longitude = 1 };
    private static readonly Way _way = new() { Id = 10, Nodes = new long[] { 1 } };

    [TestMethod]
    public void MissedNodeIsReportedWhenFileHasOnlyNodes() =>
        AssertMissed(new OsmGeo[] { _node }, nodeIds: new long[] { 1, 99 }, wayIds: null, relationIds: null);

    [TestMethod]
    public void MissedWayIsReportedWhenFileHasNoRelations() =>
        AssertMissed(new OsmGeo[] { _node, _way }, nodeIds: null, wayIds: new long[] { 10, 99 }, relationIds: null);

    [TestMethod]
    public void AllMissedAreReportedWhenFileHasNoRelations() =>
        AssertMissed(
            new OsmGeo[] { _node, _way },
            nodeIds: new long[] { 1, 99 }, wayIds: new long[] { 10, 99 }, relationIds: new long[] { 99 });

    [TestMethod]
    public void MissedNodeIsReportedWhenWaysAreSkipped() =>
        AssertMissed(
            new OsmGeo[] { _node, _way },
            nodeIds: new long[] { 1, 99 }, wayIds: null, relationIds: new long[] { 99 });

    private static void AssertMissed(OsmGeo[] source, long[]? nodeIds, long[]? wayIds, long[]? relationIds)
    {
        var pbfPath = SyntheticPbf.Create(source);

        try
        {
            var geos = OsmService.LoadObjects(pbfPath, new GeoRequest(nodeIds, wayIds, relationIds));

            Assert.AreEqual(nodeIds != null ? 1 : 0, geos.Nodes.Count);
            Assert.AreEqual(wayIds != null ? 1 : 0, geos.Ways.Count);
            CollectionAssert.AreEqual(ExpectedMissed(nodeIds), geos.MissedNodeIds.ToArray());
            CollectionAssert.AreEqual(ExpectedMissed(wayIds), geos.MissedWayIds.ToArray());
            CollectionAssert.AreEqual(ExpectedMissed(relationIds), geos.MissedRelationIds.ToArray());
        }
        finally
        {
            File.Delete(pbfPath);
        }
    }

    private static long[] ExpectedMissed(long[]? ids) => ids != null ? new long[] { 99 } : new long[0];
}
