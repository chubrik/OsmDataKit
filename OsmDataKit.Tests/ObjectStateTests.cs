namespace OsmDataKit.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using OsmSharp;
using System.IO;
using System.Linq;

[TestClass]
public class ObjectStateTests
{
    private static readonly OsmLoader _loader = new();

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
        var geos = _loader.LoadObjects(_pbfPath, _request);
        var way = geos.Ways.Single();
        var relation = geos.Relations.Single();

        Assert.AreEqual(0, way.Nodes.Count);
        CollectionAssert.AreEqual(new[] { 1, MissingId }, way.MissingNodeIds.ToArray());
        Assert.IsFalse(way.IsFullyLoaded());

        Assert.AreEqual(0, relation.Members.Count);
        Assert.AreEqual(2, relation.MissingMembers.Count);
        Assert.IsFalse(relation.IsFullyLoaded());
        Assert.AreEqual(0, relation.AllChildNodes().Count());
        Assert.AreEqual(0, relation.AllChildWays().Count());
        Assert.AreEqual(0, relation.AllChildRelations().Count());
    }

    [TestMethod]
    public void CompleteObjectsKeepOnlyMissingChildren()
    {
        var geos = _loader.LoadCompleteObjects(_pbfPath, _request);
        var way = geos.RootWays.Single();
        var relation = geos.RootRelations.Single();

        CollectionAssert.AreEqual(new long[] { 1 }, way.Nodes.Select(i => i.Id).ToArray());
        CollectionAssert.AreEqual(new[] { MissingId }, way.MissingNodeIds.ToArray());
        Assert.IsFalse(way.IsFullyLoaded());

        Assert.AreEqual(1, relation.Members.Single().Id);
        Assert.AreEqual(MissingId, relation.MissingMembers.Single().Id);
        Assert.IsFalse(relation.IsFullyLoaded());
    }

    [TestMethod]
    public void CompleteObjectsWithAllChildrenHaveNoMissing()
    {
        var pbfPath = SyntheticPbf.Create(
            new Node { Id = 1, Latitude = 1, Longitude = 1 },
            new Way { Id = 10, Nodes = new long[] { 1, 1 } },
            new Relation { Id = 20, Members = new[] { new RelationMember(10, "outer", OsmGeoType.Way) } });

        try
        {
            var geos = _loader.LoadCompleteObjects(pbfPath, _request);
            var relation = geos.RootRelations.Single();
            var way = relation.Members.Ways().Single();

            Assert.AreEqual(2, way.Nodes.Count);
            Assert.AreEqual(0, way.MissingNodeIds.Count);
            Assert.IsTrue(way.IsFullyLoaded());

            Assert.AreEqual(0, relation.MissingMembers.Count);
            Assert.IsTrue(relation.IsFullyLoaded());
        }
        finally
        {
            File.Delete(pbfPath);
        }
    }
    [TestMethod]
    public void IsFullyLoadedWorksThroughBaseType()
    {
        var node = new NodeObject(1, 1f, 1f);

        GeoObject[] loaded = { node, new WayObject(10, new[] { node }) };
        GeoObject[] notLoaded = { new WayObject(11, new long[] { 1 }), new RelationObject(20, new[] { new RelationMemberInfo(OsmGeoType.Node, 1, null) }) };

        Assert.IsTrue(loaded.All(i => i.IsFullyLoaded()));
        Assert.IsFalse(notLoaded.Any(i => i.IsFullyLoaded()));
    }
}
