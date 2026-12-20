namespace OsmDataKit.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using OsmSharp;
using OsmSharp.Tags;
using System;
using System.IO;
using System.Linq;

[TestClass]
public class CacheTests
{
    private const string CacheName = "cache";

    private static readonly GeoRequest _request =
        new(new long[] { 1, 97 }, new long[] { 10, 98 }, new long[] { 20, 99 });

    private static string CachePath => Path.Combine(OsmService.CacheDirectory, CacheName + ".json");

    [TestInitialize]
    public void Initialize()
    {
        OsmService.CacheDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(OsmService.CacheDirectory);
    }

    [TestCleanup]
    public void Cleanup() => Directory.Delete(OsmService.CacheDirectory, recursive: true);

    [TestMethod]
    public void AllDataIsReadFromCache()
    {
        var pbfPath = SyntheticPbf.Create(
            new Node { Id = 1, Latitude = 1.5, Longitude = -2.5, Tags = new TagsCollection(new Tag("name", "\u041c\u0438\u043d\u0441\u043a \"1\"")) },
            new Way { Id = 10, Nodes = new long[] { 1, 2 } },
            new Relation { Id = 20, Members = new[] { new RelationMember(10, "outer", OsmGeoType.Way) } });

        GeoObjectSet expected;

        try
        {
            expected = OsmService.LoadObjects(pbfPath, CacheName, _request);
        }
        finally
        {
            File.Delete(pbfPath);
        }

        // The source is deleted, so this is read from cache
        var actual = OsmService.LoadObjects(pbfPath, CacheName, _request);

        Assert.AreEqual(expected.Nodes.Single().Location, actual.Nodes.Single().Location);
        AssertData(expected);
        AssertData(actual);
        CollectionAssert.AreEqual(new[] { CachePath }, Directory.GetFiles(OsmService.CacheDirectory));
    }

    [TestMethod]
    public void CacheOfPreviousVersionsIsRead()
    {
        File.WriteAllText(CachePath,
            "{\"Nodes\":[{\"i\":1,\"g\":{\"name\":\"\u041c\u0438\u043d\u0441\u043a \\u00221\\u0022\"},\"l\":[1.5,-2.5]}]," +
            "\"Ways\":[{\"i\":10,\"n\":[1,2]}]," +
            "\"Relations\":[{\"i\":20,\"m\":[{\"t\":1,\"i\":10,\"r\":\"outer\"}]}]," +
            "\"MissedNodeIds\":[97],\"MissedWayIds\":[98],\"MissedRelationIds\":[99]}");

        AssertData(OsmService.LoadObjects("none.osm.pbf", CacheName, _request));
    }

    [TestMethod]
    public void FailedWriteLeavesNoFiles()
    {
        var pbfPath = SyntheticPbf.Create(new Node { Id = 1, Latitude = 1, Longitude = 1 });

        // A directory with the name of the cache file makes the final move fail
        Directory.CreateDirectory(CachePath);

        try
        {
            Assert.ThrowsException<IOException>(() => OsmService.LoadObjects(pbfPath, CacheName, _request));
        }
        finally
        {
            File.Delete(pbfPath);
        }

        Assert.AreEqual(0, Directory.GetFiles(OsmService.CacheDirectory).Length);
    }

    private static void AssertData(GeoObjectSet geos)
    {
        var node = geos.Nodes.Single();
        var way = geos.Ways.Single();
        var relation = geos.Relations.Single();
        var member = relation.MissedMembers!.Single();

        Assert.AreEqual(1, node.Id);
        Assert.AreEqual(1.5f, node.Latitude, 0.00001f);
        Assert.AreEqual(-2.5f, node.Longitude, 0.00001f);
        Assert.AreEqual("\u041c\u0438\u043d\u0441\u043a \"1\"", node.Tags!["name"]);
        Assert.AreEqual(10, way.Id);
        CollectionAssert.AreEqual(new long[] { 1, 2 }, way.MissedNodeIds!.ToArray());
        Assert.AreEqual(20, relation.Id);
        Assert.AreEqual(OsmGeoType.Way, member.Type);
        Assert.AreEqual(10, member.Id);
        Assert.AreEqual("outer", member.Role);
        CollectionAssert.AreEqual(new long[] { 97 }, geos.MissedNodeIds.ToArray());
        CollectionAssert.AreEqual(new long[] { 98 }, geos.MissedWayIds.ToArray());
        CollectionAssert.AreEqual(new long[] { 99 }, geos.MissedRelationIds.ToArray());
    }
}
