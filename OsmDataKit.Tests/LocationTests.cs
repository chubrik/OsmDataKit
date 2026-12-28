namespace OsmDataKit.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using OsmSharp;
using OsmSharp.Streams;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

[TestClass]
public class LocationTests : TestsBase
{
    private const string CacheName = "cache";

    private static readonly Regex _cacheLocationRegex = new(@"""l"":\[([^\]]*)\]");
    private static readonly Regex _cleanCoordinateRegex = new(@"^-?(\d{1,3}(\.\d{1,7})?|\d(\.\d{1,2})?E-0[5-7])$");
    private static readonly Regex _cleanLocationRegex = new(@"^-?\d{1,2}(\.\d{1,7})?,-?\d{1,3}(\.\d{1,7})?$");

    private OsmLoader _loader = null!;

    private string CachePath => Path.Combine(_loader.CacheDirectory, CacheName + ".json");

    [TestInitialize]
    public void Initialize() => _loader = new OsmLoader(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()));

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_loader.CacheDirectory))
            Directory.Delete(_loader.CacheDirectory, recursive: true);
    }

    [TestMethod]
    public void OsmSharpCoordinatesKeepOsmPrecision()
    {
        var count = 0;
        var offGridCount = 0;
        var tailCount = 0;
        var shiftedCount = 0;
        var longCount = 0;

        using (var stream = File.OpenRead(PbfPath))
        {
            var source = new PBFOsmStreamSource(stream);

            while (source.MoveNext(ignoreNodes: false, ignoreWays: true, ignoreRelations: true))
            {
                var node = (Node)source.Current();
                var location = new Location(node.Latitude!.Value, node.Longitude!.Value);

                Check(node.Latitude.Value, location.Latitude);
                Check(node.Longitude.Value, location.Longitude);
                count++;
            }
        }

        void Check(double source, double actual)
        {
            var scaled = source * 1e7;

            if (Math.Abs(scaled - Math.Round(scaled)) > 1e-3)
                offGridCount++;

            if (source != actual)
                tailCount++;

            if (Math.Abs(source - actual) > 1e-12)
                shiftedCount++;

#if NET
            // .NET Framework does not format doubles as the shortest round-trippable string
            if (!_cleanCoordinateRegex.IsMatch(actual.ToString(CultureInfo.InvariantCulture)))
                longCount++;
#endif
        }

        Console.WriteLine($"{count} nodes, {tailCount} of {count * 2} source coordinates have a binary tail");

        Assert.IsTrue(count > 100_000);
        Assert.AreEqual(0, offGridCount);
        Assert.AreEqual(0, shiftedCount);
        Assert.AreEqual(0, longCount);
    }

    [TestMethod]
    public void OsmSharpCoordinatesAreCachedWithoutTails()
    {
        var expected = _loader.LoadObjects(PbfPath, CacheName, i => i.Type == OsmGeoType.Node && i.Id % 20 == 0);
        var cachedLocations = _cacheLocationRegex.Matches(File.ReadAllText(CachePath)).Cast<Match>().Select(i => i.Groups[1].Value).ToList();
        var actual = _loader.LoadObjects("none.osm.pbf", CacheName, _ => true);

        Assert.IsTrue(expected.Nodes.Count > 10_000);
        Assert.AreEqual(expected.Nodes.Count, cachedLocations.Count);
        Assert.AreEqual(0, cachedLocations.Count(i => !_cleanLocationRegex.IsMatch(i)));

        CollectionAssert.AreEqual(
            expected.Nodes.Select(i => (i.Id, i.Location)).ToList(),
            actual.Nodes.Select(i => (i.Id, i.Location)).ToList());
    }

    [TestMethod]
    public void CoordinatesAreCachedAsShortDecimals()
    {
        var pbfPath = SyntheticPbf.Create(
            new Node { Id = 1, Latitude = 0, Longitude = 0 },
            new Node { Id = 2, Latitude = -0.5, Longitude = 0.0000001 },
            new Node { Id = 3, Latitude = 90, Longitude = -180 },
            new Node { Id = 4, Latitude = 53.9045398, Longitude = 27.561482 },
            new Node { Id = 5, Latitude = -0.0000001, Longitude = 12.34567 },
            new Node { Id = 6, Latitude = -89.9999999, Longitude = 179.9999999 });

        try
        {
            _loader.LoadObjects(pbfPath, CacheName, _ => true);
        }
        finally
        {
            File.Delete(pbfPath);
        }

        CollectionAssert.AreEqual(
            new[]
            {
                "0,0",
                "-0.5,0.0000001",
                "90,-180",
                "53.9045398,27.561482",
                "-0.0000001,12.34567",
                "-89.9999999,179.9999999",
            },
            _cacheLocationRegex.Matches(File.ReadAllText(CachePath)).Cast<Match>().Select(i => i.Groups[1].Value).ToList());
    }

    [TestMethod]
    public void BinaryTailIsDropped()
    {
        var location = new Location(53.904539800000006, 27.561481999999998);

        Assert.AreEqual(new Location(53.9045398, 27.561482), location);
        Assert.AreEqual(53.9045398, location.Latitude);
        Assert.AreEqual(27.561482, location.Longitude);
    }

    [TestMethod]
    public void SinglePrecisionCacheIsRead()
    {
        Directory.CreateDirectory(_loader.CacheDirectory);

        File.WriteAllText(CachePath,
            "{\"Nodes\":[{\"i\":1,\"l\":[53.90454,27.561483]}],\"Ways\":[],\"Relations\":[]," +
            "\"MissingNodeIds\":[],\"MissingWayIds\":[],\"MissingRelationIds\":[]}");

        var node = _loader.LoadObjects("none.osm.pbf", CacheName, _ => true).Nodes.Single();

        Assert.AreEqual(53.90454, node.Latitude);
        Assert.AreEqual(27.561483, node.Longitude);
    }

    [TestMethod]
    public void InvalidCoordinatesAreRejected()
    {
        foreach (var value in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, 90.0000001, -90.0000001 })
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new Location(value, 0), value.ToString());

        foreach (var value in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, 180.0000001, -180.0000001 })
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new Location(0, value), value.ToString());
    }
}
