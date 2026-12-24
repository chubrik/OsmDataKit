namespace OsmDataKit.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using OsmSharp;
using System.Linq;

[TestClass]
public class Tests : TestsBase
{
    [TestMethod]
    public void ValidatePbf()
    {
        OsmLoader.ValidateSource(PbfPath);
    }

    [TestMethod]
    public void LoadByFilter()
    {
        for (var i = 0; i < 2; i++)
        {
            var geos = OsmLoader.LoadObjects(PbfPath, "Places", i => i.Tags.ContainsKey("place"));
            Assert.IsTrue(geos.Nodes.Count > 100);
            Assert.IsTrue(geos.Ways.Count > 5000);
            Assert.IsTrue(geos.Relations.Count > 1000);
            Assert.IsTrue(geos.MissingNodeIds.Count == 0);
            Assert.IsTrue(geos.MissingWayIds.Count == 0);
            Assert.IsTrue(geos.MissingRelationIds.Count == 0);
        }
    }

    [TestMethod]
    public void LoadRelationObject()
    {
        // https://www.openstreetmap.org/relation/2969204
        var title = "Vega Island";
        long relationId = 2969204;

        var request = new GeoRequest { RelationIds = new[] { relationId } };
        var completeGeos = OsmLoader.LoadCompleteObjects(PbfPath, cacheName: title, request);

        Assert.IsTrue(completeGeos.RootNodes.Count == 0);
        Assert.IsTrue(completeGeos.RootWays.Count == 0);
        Assert.IsTrue(completeGeos.RootRelations.Count == 1);
        Assert.IsTrue(completeGeos.MissingNodeIds.Count == 0);
        Assert.IsTrue(completeGeos.MissingWayIds.Count == 0);
        Assert.IsTrue(completeGeos.MissingRelationIds.Count == 0);

        var relation = completeGeos.RootRelations.Single();

        Assert.IsTrue(relation.Type == OsmGeoType.Relation);
        Assert.IsTrue(relation.Id == relationId);
        Assert.IsTrue(relation.Tags["type"] == "multipolygon");
        Assert.IsTrue(relation.Tags["place"] == "island");
        Assert.IsTrue(relation.Members.Count > 100);
        Assert.IsTrue(relation.IsFullyLoaded());
    }
}
