namespace OsmDataKit.Tests;

using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OsmSharp;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

[TestClass]
public class CancellationTests
{
    private const string CacheName = "cancellation";

    private static readonly GeoRequest _request = new(relationIds: [20]);

    private string _pbfPath = null!;
    private string _cacheDirectory = null!;
    private ListLogger _logger = null!;
    private OsmLoader _loader = null!;

    [TestInitialize]
    public void Initialize()
    {
        _pbfPath = SyntheticPbf.Create(
            new Node { Id = 1, Latitude = 1, Longitude = 1 },
            new Node { Id = 2, Latitude = 2, Longitude = 2 },
            new Way { Id = 10, Nodes = [1, 2] },
            new Relation { Id = 20, Members = [new RelationMember(10, "outer", OsmGeoType.Way)] });

        _cacheDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        _logger = new ListLogger();
        _loader = new OsmLoader(_cacheDirectory, _logger);
    }

    [TestCleanup]
    public void Cleanup()
    {
        File.Delete(_pbfPath);

        if (Directory.Exists(_cacheDirectory))
            Directory.Delete(_cacheDirectory, recursive: true);
    }

    [TestMethod]
    public void CanceledTokenStopsEveryMethod()
    {
        var token = new CancellationToken(canceled: true);

        var actions = new Action[]
        {
            () => _loader.ValidateSource(_pbfPath, token),
            () => _loader.LoadObjects(_pbfPath, _ => true, token),
            () => _loader.LoadObjects(_pbfPath, CacheName, _ => true, token),
            () => _loader.LoadObjects(_pbfPath, _request, token),
            () => _loader.LoadObjects(_pbfPath, CacheName, _request, token),
            () => _loader.LoadCompleteObjects(_pbfPath, _ => true, cancellationToken: token),
            () => _loader.LoadCompleteObjects(_pbfPath, CacheName, _ => true, cancellationToken: token),
            () => _loader.LoadCompleteObjects(_pbfPath, _request, cancellationToken: token),
            () => _loader.LoadCompleteObjects(_pbfPath, CacheName, _request, cancellationToken: token),
        };

        foreach (var action in actions)
            Assert.ThrowsException<OperationCanceledException>(action);

        Assert.IsFalse(Directory.Exists(_cacheDirectory));
    }

    [TestMethod]
    public void LoadIsCanceledWhileReadingTheFile()
    {
        using var cancellation = new CancellationTokenSource();
        var entryCount = 0;

        bool filter(OsmGeo geo)
        {
            entryCount++;
            cancellation.Cancel();
            return true;
        }

        Assert.ThrowsException<OperationCanceledException>(
            () => _loader.LoadObjects(_pbfPath, filter, cancellation.Token));

        Assert.AreEqual(1, entryCount);
    }

    [TestMethod]
    public void CompleteLoadIsCanceledBetweenSteps()
    {
        using var cancellation = new CancellationTokenSource();
        _logger.OnLine = line => { if (line.Contains("Step 1 - completed")) cancellation.Cancel(); };

        Assert.ThrowsException<OperationCanceledException>(
            () => _loader.LoadCompleteObjects(_pbfPath, CacheName, _request, cancellationToken: cancellation.Token));

        Assert.IsFalse(_logger.Lines.Any(i => i.Contains("Step 2")));

        // The finished step stays in the cache, the result does not
        Assert.IsTrue(File.Exists(Path.Combine(_cacheDirectory, CacheName + " - step 1.json")));
        Assert.IsFalse(File.Exists(Path.Combine(_cacheDirectory, CacheName + ".json")));
    }

    [TestMethod]
    public void CanceledLoadCanBeRepeated()
    {
        using var cancellation = new CancellationTokenSource();
        _logger.OnLine = line => { if (line.Contains("Step 1 - completed")) cancellation.Cancel(); };

        Assert.ThrowsException<OperationCanceledException>(
            () => _loader.LoadCompleteObjects(_pbfPath, CacheName, _request, cancellationToken: cancellation.Token));

        _logger.OnLine = null;
        var complete = _loader.LoadCompleteObjects(_pbfPath, CacheName, _request);

        var relation = complete.RootRelations.Single();
        Assert.IsTrue(relation.IsFullyLoaded());
        Assert.AreEqual(2, ((WayObject)relation.Members.Single().Geo).Nodes.Count);
    }

    [TestMethod]
    public void CancellationIsLoggedAsWarning()
    {
        Assert.ThrowsException<OperationCanceledException>(
            () => _loader.LoadObjects(_pbfPath, _request, new CancellationToken(canceled: true)));

        Assert.IsTrue(_logger.Lines.Single(i => i.Contains(" - canceled in ")).StartsWith("Warning "));
        Assert.IsFalse(_logger.Lines.Any(i => i.Contains(" - failed in ")));
    }

    private sealed class ListLogger : ILogger
    {
        public List<string> Lines { get; } = [];

        public Action<string>? OnLine { get; set; }

        public bool IsEnabled(LogLevel logLevel) => true;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var line = $"{logLevel} {formatter(state, exception)}";
            Lines.Add(line);
            OnLine?.Invoke(line);
        }
    }
}
