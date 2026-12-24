namespace OsmDataKit.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using OsmSharp;
using System;
using System.IO;
using System.Linq;

[TestClass]
public class EmptyObjectsTests
{
    private OsmLoader _loader = null!;
    private string _pbfPath = null!;

    [TestInitialize]
    public void Initialize()
    {
        _loader = new OsmLoader(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()));

        _pbfPath = SyntheticPbf.Create(
            new Node { Id = 1, Latitude = 1, Longitude = 1 },
            new Way { Id = 10, Nodes = new long[0] },
            new Relation { Id = 20, Members = new RelationMember[0] });
    }

    [TestCleanup]
    public void Cleanup()
    {
        File.Delete(_pbfPath);

        if (Directory.Exists(_loader.CacheDirectory))
            Directory.Delete(_loader.CacheDirectory, recursive: true);
    }

    [TestMethod]
    public void EmptyRelationIsReadFromCache()
    {
        var request = new GeoRequest { RelationIds = new long[] { 20 } };

        for (var i = 0; i < 2; i++)
        {
            var geos = _loader.LoadObjects(_pbfPath, cacheName: "relation", request);
            var relation = geos.Relations.Single();

            Assert.AreEqual(20, relation.Id);
            Assert.AreEqual(0, relation.MissingMembers.Count);
        }
    }

    [TestMethod]
    public void EmptyWayIsReadFromCache()
    {
        var request = new GeoRequest { WayIds = new long[] { 10 } };

        for (var i = 0; i < 2; i++)
        {
            var geos = _loader.LoadObjects(_pbfPath, cacheName: "way", request);
            var way = geos.Ways.Single();

            Assert.AreEqual(10, way.Id);
            Assert.AreEqual(0, way.MissingNodeIds.Count);
        }
    }

    [TestMethod]
    public void EmptyCompleteObjectsAreReadFromCache()
    {
        var request = new GeoRequest { WayIds = new long[] { 10 }, RelationIds = new long[] { 20 } };

        for (var i = 0; i < 2; i++)
        {
            var geos = _loader.LoadCompleteObjects(_pbfPath, cacheName: "complete", request);
            var way = geos.RootWays.Single();
            var relation = geos.RootRelations.Single();

            Assert.AreEqual(0, way.Nodes.Count);
            Assert.AreEqual(0, relation.Members.Count);
            Assert.IsTrue(way.IsFullyLoaded());
            Assert.IsTrue(relation.IsFullyLoaded());
        }
    }
}
