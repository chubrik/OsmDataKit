namespace OsmDataKit.Tests;

using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OsmSharp;
using OsmSharp.Tags;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

[TestClass]
public class DuplicateIdsTests
{
    private const string First = "first";
    private const string Second = "second";

    private string _pbfPath = null!;
    private ListLogger _logger = null!;
    private OsmLoader _loader = null!;

    [TestInitialize]
    public void Initialize()
    {
        // Every object with the ID 1, 10 or 20 is written twice
        _pbfPath = SyntheticPbf.Create(
            Node(1, First), Node(1, Second), Node(2, First),
            Way(10, First), Way(10, Second), Way(11, First),
            Relation(20, First), Relation(20, Second), Relation(21, First));

        _logger = new ListLogger();
        _loader = new OsmLoader(logger: _logger);
    }

    [TestCleanup]
    public void Cleanup() => File.Delete(_pbfPath);

    [TestMethod]
    public void LoadByFilterKeepsFirstEntry()
    {
        var geos = _loader.LoadObjects(_pbfPath, _ => true);

        AssertFirstEntries(geos.Nodes, geos.Ways, geos.Relations);
        AssertSkipped(3);
    }

    [TestMethod]
    public void LoadByIdsKeepsFirstEntry()
    {
        var geos = _loader.LoadObjects(_pbfPath, new GeoRequest([1, 2], [10, 11], [20, 21]));

        AssertFirstEntries(geos.Nodes, geos.Ways, geos.Relations);
        AssertSkipped(3);
        Assert.AreEqual(0, geos.MissingNodeIds.Count + geos.MissingWayIds.Count + geos.MissingRelationIds.Count);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void LoadCompleteByFilterKeepsFirstEntry(bool lowMemoryMode)
    {
        var complete = _loader.LoadCompleteObjects(_pbfPath, _ => true, lowMemoryMode);

        AssertFirstEntries(complete.AllNodes(), complete.AllWays(), complete.AllRelations());
        Assert.IsTrue(complete.RootRelations.All(i => i.IsFullyLoaded()));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void LoadCompleteByIdsKeepsFirstEntry(bool lowMemoryMode)
    {
        var complete = _loader.LoadCompleteObjects(_pbfPath, new GeoRequest(relationIds: [20, 21]), lowMemoryMode);

        // Both relations refer to the way 10 only
        AssertFirstEntries(complete.AllNodes(), 1, 2);
        AssertFirstEntries(complete.AllWays(), 10);
        AssertFirstEntries(complete.AllRelations(), 20, 21);
        Assert.IsTrue(complete.RootRelations.All(i => i.IsFullyLoaded()));
    }

    [TestMethod]
    public void NothingIsLoggedWithoutDuplicates()
    {
        var pbfPath = SyntheticPbf.Create(Node(1, First), Node(2, First));

        try
        {
            _loader.LoadObjects(pbfPath, _ => true);
            _loader.ValidateSource(pbfPath);

            Assert.IsFalse(_logger.Lines.Any(i => i.Contains("repeated ID")));
        }
        finally
        {
            File.Delete(pbfPath);
        }
    }

    [TestMethod]
    public void ValidateSourceCountsDuplicates()
    {
        _loader.ValidateSource(_pbfPath);

        CollectionAssert.Contains(_logger.Lines, "Warning 3 entries have a repeated ID");
        Assert.IsFalse(_logger.Lines.Any(i => i.Contains("not sorted")));
    }

    private static void AssertFirstEntries(
        IEnumerable<NodeObject> nodes, IEnumerable<WayObject> ways, IEnumerable<RelationObject> relations)
    {
        AssertFirstEntries(nodes, 1, 2);
        AssertFirstEntries(ways, 10, 11);
        AssertFirstEntries(relations, 20, 21);
    }

    private static void AssertFirstEntries(IEnumerable<GeoObject> geos, params long[] expectedIds)
    {
        var list = geos.OrderBy(i => i.Id).ToList();

        CollectionAssert.AreEqual(expectedIds, list.Select(i => i.Id).ToArray());
        Assert.IsTrue(list.All(i => i.Tags["entry"] == First));
    }

    private void AssertSkipped(int count) =>
        CollectionAssert.Contains(_logger.Lines, $"Warning {count} entries with a repeated ID skipped");

    private static Node Node(long id, string entry) =>
        new() { Id = id, Latitude = 1, Longitude = 1, Tags = Tags(entry) };

    private static Way Way(long id, string entry) =>
        new() { Id = id, Nodes = [1, 2], Tags = Tags(entry) };

    private static Relation Relation(long id, string entry) =>
        new() { Id = id, Members = [new RelationMember(10, "outer", OsmGeoType.Way)], Tags = Tags(entry) };

    private static TagsCollection Tags(string entry) => new(new Tag("entry", entry));

    private sealed class ListLogger : ILogger
    {
        public List<string> Lines { get; } = [];

        public bool IsEnabled(LogLevel logLevel) => true;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Lines.Add($"{logLevel} {formatter(state, exception)}");
    }
}
