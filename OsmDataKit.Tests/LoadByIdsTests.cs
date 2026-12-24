namespace OsmDataKit.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using OsmSharp;
using System.IO;
using System.Linq;

[TestClass]
public class LoadByIdsTests
{
    private static readonly OsmLoader _loader = new();

    private const long MissingId = 99;

    private string _pbfPath = null!;

    [TestInitialize]
    public void Initialize()
    {
        _pbfPath = SyntheticPbf.Create(
            new Node { Id = 1, Latitude = 1, Longitude = 1 },
            new Node { Id = 2, Latitude = 2, Longitude = 2 },
            new Way { Id = 10, Nodes = new long[] { 1, 2 } },
            new Way { Id = 11, Nodes = new long[] { 1, 2 } },
            new Relation
            {
                Id = 20,
                Members = new[]
                {
                    new RelationMember(MissingId, "label", OsmGeoType.Node),
                    new RelationMember(10, "outer", OsmGeoType.Way)
                }
            },
            new Relation { Id = 21, Members = new[] { new RelationMember(11, "outer", OsmGeoType.Way) } });
    }

    [TestCleanup]
    public void Cleanup() => File.Delete(_pbfPath);

    [TestMethod]
    public void FirstWayIsLoadedWhenNodeIsMissing()
    {
        var request = new GeoRequest(new[] { MissingId }, new long[] { 10 }, null);
        var geos = _loader.LoadObjects(_pbfPath, request);

        CollectionAssert.AreEqual(new[] { MissingId }, geos.MissingNodeIds.ToArray());
        CollectionAssert.AreEqual(new long[] { 10 }, geos.Ways.Select(i => i.Id).ToArray());
        Assert.AreEqual(0, geos.MissingWayIds.Count);
    }

    [TestMethod]
    public void FirstRelationIsLoadedWhenWayIsMissing()
    {
        var request = new GeoRequest(null, new[] { MissingId }, new long[] { 20 });
        var geos = _loader.LoadObjects(_pbfPath, request);

        CollectionAssert.AreEqual(new[] { MissingId }, geos.MissingWayIds.ToArray());
        CollectionAssert.AreEqual(new long[] { 20 }, geos.Relations.Select(i => i.Id).ToArray());
        Assert.AreEqual(0, geos.MissingRelationIds.Count);
    }

    [TestMethod]
    public void FirstWayIsLoadedIntoCompleteRelationWhenNodeIsMissing()
    {
        var request = new GeoRequest { RelationIds = new long[] { 20 } };
        var geos = _loader.LoadCompleteObjects(_pbfPath, request);

        CollectionAssert.AreEqual(new[] { MissingId }, geos.MissingNodeIds.ToArray());
        Assert.AreEqual(0, geos.MissingWayIds.Count);
        Assert.AreEqual(10, geos.RootRelations.Single().Members.Ways().Single().Id);
    }
}
