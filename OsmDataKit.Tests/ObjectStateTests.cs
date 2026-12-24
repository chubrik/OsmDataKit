namespace OsmDataKit.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using OsmSharp;
using System.IO;
using System.Linq;

[TestClass]
public class ObjectStateTests
{
    private const long MissingId = 99;

    private static readonly GeoRequest _request = new() { WayIds = new long[] { 10 }, RelationIds = new long[] { 20 } };

    private string _pbfPath = null!;

    [TestInitialize]
    public void Initialize() =>
        _pbfPath = SyntheticPbf.Create(
            new Node { Id = 1, Latitude = 1, Longitude = 1 },
            new Way { Id = 10, Nodes = new long[] { 1, MissingId } },
            new Relation
            {
                Id = 20,
                Members = new[]
                {
                    new RelationMember(1, "label", OsmGeoType.Node),
                    new RelationMember(MissingId, "outer", OsmGeoType.Way)
                }
            });

    [TestCleanup]
    public void Cleanup() => File.Delete(_pbfPath);

    [TestMethod]
    public void ElementaryObjectsHaveNoChildren()
    {
        var geos = OsmService.LoadObjects(_pbfPath, _request);
        var way = geos.Ways.Single();
        var relation = geos.Relations.Single();

        Assert.AreEqual(0, way.Nodes.Count);
        CollectionAssert.AreEqual(new[] { 1, MissingId }, way.MissedNodeIds.ToArray());
        Assert.IsFalse(way.IsComplete);

        Assert.AreEqual(0, relation.Members.Count);
        Assert.AreEqual(2, relation.MissedMembers.Count);
        Assert.IsFalse(relation.IsComplete());
        Assert.AreEqual(0, relation.AllChildNodes().Count());
        Assert.AreEqual(0, relation.AllChildWays().Count());
        Assert.AreEqual(0, relation.AllChildRelations().Count());
    }

    [TestMethod]
    public void CompleteObjectsKeepOnlyMissedChildren()
    {
        var geos = OsmService.LoadCompleteObjects(_pbfPath, _request);
        var way = geos.RootWays.Single();
        var relation = geos.RootRelations.Single();

        CollectionAssert.AreEqual(new long[] { 1 }, way.Nodes.Select(i => i.Id).ToArray());
        CollectionAssert.AreEqual(new[] { MissingId }, way.MissedNodeIds.ToArray());
        Assert.IsFalse(way.IsComplete);

        Assert.AreEqual(1, relation.Members.Single().Id);
        Assert.AreEqual(MissingId, relation.MissedMembers.Single().Id);
        Assert.IsFalse(relation.IsComplete());
    }

    [TestMethod]
    public void CompleteObjectsWithAllChildrenHaveNoMissed()
    {
        var pbfPath = SyntheticPbf.Create(
            new Node { Id = 1, Latitude = 1, Longitude = 1 },
            new Way { Id = 10, Nodes = new long[] { 1, 1 } },
            new Relation { Id = 20, Members = new[] { new RelationMember(10, "outer", OsmGeoType.Way) } });

        try
        {
            var geos = OsmService.LoadCompleteObjects(pbfPath, _request);
            var relation = geos.RootRelations.Single();
            var way = relation.Members.Ways().Single();

            Assert.AreEqual(2, way.Nodes.Count);
            Assert.AreEqual(0, way.MissedNodeIds.Count);
            Assert.IsTrue(way.IsComplete);

            Assert.AreEqual(0, relation.MissedMembers.Count);
            Assert.IsTrue(relation.IsComplete());
        }
        finally
        {
            File.Delete(pbfPath);
        }
    }
}
