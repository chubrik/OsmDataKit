namespace OsmDataKit.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using OsmSharp;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

[TestClass]
public class CyclicRelationsTests
{
    private static readonly OsmLoader _loader = new();

    private string _pbfPath = null!;

    [TestInitialize]
    public void Initialize()
    {
        // 18 <-> 19, 20 <-> 21, 22 -> 22, 23 -> 20, 24 <-> 25 -> 19
        _pbfPath = SyntheticPbf.Create(
            new Node { Id = 1, Latitude = 1, Longitude = 1 },
            new Node { Id = 2, Latitude = 2, Longitude = 2 },
            new Way { Id = 10, Nodes = new long[] { 1, 2 } },
            new Way { Id = 11, Nodes = new long[] { 1, 2 } },
            Relation(18, Member(OsmGeoType.Relation, 19)),
            Relation(19, Member(OsmGeoType.Relation, 18)),
            Relation(20, Member(OsmGeoType.Way, 10), Member(OsmGeoType.Relation, 21)),
            Relation(21, Member(OsmGeoType.Way, 11), Member(OsmGeoType.Relation, 20)),
            Relation(22, Member(OsmGeoType.Relation, 22)),
            Relation(23, Member(OsmGeoType.Relation, 20)),
            Relation(24, Member(OsmGeoType.Relation, 25)),
            Relation(25, Member(OsmGeoType.Relation, 24), Member(OsmGeoType.Relation, 19)));
    }

    [TestCleanup]
    public void Cleanup() => File.Delete(_pbfPath);

    [TestMethod]
    [DataRow(20L, false)]
    [DataRow(21L, false)]
    [DataRow(22L, false)]
    [DataRow(20L, true)]
    [DataRow(21L, true)]
    public void RequestedRelationIsRoot(long relationId, bool lowMemoryMode)
    {
        var request = new GeoRequest { RelationIds = new[] { relationId } };
        var geos = _loader.LoadCompleteObjects(_pbfPath, request, lowMemoryMode: lowMemoryMode);

        AssertIds(new[] { relationId }, geos.RootRelations);
    }

    [TestMethod]
    public void RequestedRelationIsRootWhenReadFromCache()
    {
        var loader = new OsmLoader(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()));

        try
        {
            var request = new GeoRequest { RelationIds = new long[] { 21 } };

            for (var i = 0; i < 2; i++)
            {
                var geos = loader.LoadCompleteObjects(_pbfPath, cacheName: "cycle", request);
                AssertIds(new long[] { 21 }, geos.RootRelations);
            }
        }
        finally
        {
            Directory.Delete(loader.CacheDirectory, recursive: true);
        }
    }

    [TestMethod]
    public void ParentOfCycleIsTheOnlyRoot()
    {
        var request = new GeoRequest { RelationIds = new long[] { 20, 23 } };
        var geos = _loader.LoadCompleteObjects(_pbfPath, request);

        AssertIds(new long[] { 23 }, geos.RootRelations);
        AssertIds(new long[] { 23, 20, 21 }, geos.AllRelations());
    }

    [TestMethod]
    public void NestedCycleIsNotRoot()
    {
        var request = new GeoRequest { RelationIds = new long[] { 18, 24 } };
        var geos = _loader.LoadCompleteObjects(_pbfPath, request);

        AssertIds(new long[] { 24 }, geos.RootRelations);
    }

    [TestMethod]
    public void CycleIsTraversedOnce()
    {
        var request = new GeoRequest { RelationIds = new long[] { 20 } };
        var geos = _loader.LoadCompleteObjects(_pbfPath, request);
        var relation = geos.RootRelations.Single();

        AssertIds(new long[] { 21 }, relation.AllChildRelations());
        AssertIds(new long[] { 10, 11 }, relation.AllChildWays());
        AssertIds(new long[] { 1, 2 }, relation.AllChildNodes());
        AssertIds(new long[] { 20, 21 }, geos.AllRelations());
        Assert.IsTrue(relation.IsFullyLoaded());
        Assert.AreEqual(1.5f, relation.CenterLocation().Latitude, 0.00001f);
        Assert.AreEqual(1.5f, relation.CenterLocation().Longitude, 0.00001f);
    }

    private static Relation Relation(long id, params RelationMember[] members) =>
        new() { Id = id, Members = members };

    private static RelationMember Member(OsmGeoType type, long id) => new(id, "role", type);

    private static void AssertIds(long[] expected, IEnumerable<GeoObject> actual) =>
        CollectionAssert.AreEqual(expected, actual.Select(i => i.Id).ToArray());
}
