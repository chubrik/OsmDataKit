namespace OsmDataKit.Tests;

using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OsmDataKit.Logging;
using OsmSharp;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

[TestClass]
public class LoggingTests
{
    private static readonly GeoRequest _request = new(nodeIds: [1, 99]);

    private string _pbfPath = null!;
    private TextWriter _consoleOut = null!;
    private StringWriter _console = null!;

    [TestInitialize]
    public void Initialize()
    {
        _pbfPath = SyntheticPbf.Create(new Node { Id = 1, Latitude = 1, Longitude = 1 });
        _consoleOut = Console.Out;
        Console.SetOut(_console = new StringWriter());
    }

    [TestCleanup]
    public void Cleanup()
    {
        Console.SetOut(_consoleOut);
        File.Delete(_pbfPath);
    }

    [TestMethod]
    public void LoaderIsSilentByDefault()
    {
        var loader = new OsmLoader();

        loader.ValidateSource(_pbfPath);
        loader.LoadObjects(_pbfPath, _request);
        loader.LoadCompleteObjects(_pbfPath, _request);

        Assert.AreEqual("", _console.ToString());
    }

    [TestMethod]
    public void CustomLoggerReceivesMessages()
    {
        var logger = new ListLogger();

        new OsmLoader(logger: logger).LoadObjects(_pbfPath, _request);

        Assert.AreEqual("", _console.ToString());

        CollectionAssert.AreEqual(
            new[]
            {
                $"0 Information Load geo objects \"{_pbfPath}\" - started...",
                "1 Warning 1 nodes loaded (1 missing)",
                "1 Information 0 ways loaded",
                "1 Information 0 relations loaded",
                $"0 Information Load geo objects \"{_pbfPath}\" - completed in *",
            },
            logger.Lines);
    }

    [TestMethod]
    public void StepWithNothingToLoadIsNotLogged()
    {
        var logger = new ListLogger();

        new OsmLoader(logger: logger).LoadCompleteObjects(_pbfPath, _request);

        Assert.IsTrue(logger.Lines.Any(i => i.Contains("Step 1 - completed")));
        Assert.IsFalse(logger.Lines.Any(i => i.Contains("Step 2")));
    }

    [TestMethod]
    public void FailedStepIsLoggedAsError()
    {
        var logger = new ListLogger();

        Assert.ThrowsException<FileNotFoundException>(
            () => new OsmLoader(logger: logger).LoadObjects("none.osm.pbf", _request));

        CollectionAssert.AreEqual(
            new[]
            {
                "0 Information Load geo objects \"none.osm.pbf\" - started...",
                "0 Error Load geo objects \"none.osm.pbf\" - failed in *",
            },
            logger.Lines);
    }

    [TestMethod]
    public void ConsoleLoggerWritesNestedSteps()
    {
        new OsmLoader(logger: new OsmConsoleLogger()).LoadObjects(_pbfPath, _request);

        CollectionAssert.AreEqual(
            new[]
            {
                $"Load geo objects \"{_pbfPath}\" - started...",
                "- 1 nodes loaded (1 missing)",
                "- 0 ways loaded",
                "- 0 relations loaded",
                $"Load geo objects \"{_pbfPath}\" - completed in *",
            },
            ConsoleLines());
    }

    [TestMethod]
    public void ConsoleLoggerRespectsMinLevel()
    {
        new OsmLoader(logger: new OsmConsoleLogger(LogLevel.Warning)).LoadObjects(_pbfPath, _request);

        CollectionAssert.AreEqual(new[] { "1 nodes loaded (1 missing)" }, ConsoleLines());
    }

    [TestMethod]
    public void ConsoleLoggerCanBeUsedByApplication()
    {
        var logger = new OsmConsoleLogger();

        var result = logger.Success("Outer", () =>
        {
            logger.Info("Inner", () => logger.Warning("Message"));
            return 5;
        });

        Assert.ThrowsException<InvalidOperationException>(
            () => logger.Info("Broken", () => throw new InvalidOperationException()));

        logger.Info("After");

        Assert.AreEqual(5, result);

        CollectionAssert.AreEqual(
            new[]
            {
                "Outer - started...",
                "- Inner - started...",
                "- - Message",
                "- Inner - completed in *",
                "Outer - completed in *",
                "Broken - started...",
                "Broken - failed in *",
                "After",
            },
            ConsoleLines());
    }

    [TestMethod]
    public void ConsoleLoggerWritesCancellation()
    {
        var logger = new OsmConsoleLogger();
        var loader = new OsmLoader(logger: logger);
        var token = new CancellationToken(canceled: true);

        Assert.ThrowsException<OperationCanceledException>(
            () => logger.Info("Outer", () => loader.LoadObjects(_pbfPath, _request, token)));

        CollectionAssert.AreEqual(
            new[]
            {
                "Outer - started...",
                $"- Load geo objects \"{_pbfPath}\" - started...",
                $"- Load geo objects \"{_pbfPath}\" - canceled in *",
                "Outer - canceled in *",
            },
            ConsoleLines());
    }

    // Lines without the time prefix and with the duration replaced by "*"
    private string[] ConsoleLines() =>
        _console.ToString()
                .Split([Environment.NewLine], StringSplitOptions.RemoveEmptyEntries)
                .Select(i => MaskDuration(i.Substring("HH:mm:ss ".Length)))
                .ToArray();

    private static string MaskDuration(string line)
    {
        foreach (var marker in new[] { " - completed in ", " - failed in ", " - canceled in " })
        {
            var index = line.IndexOf(marker, StringComparison.Ordinal);

            if (index != -1)
                return line.Substring(0, index + marker.Length) + "*";
        }

        return line;
    }

    private sealed class ListLogger : ILogger
    {
        private int _depth;

        public List<string> Lines { get; } = [];

        public bool IsEnabled(LogLevel logLevel) => true;

        public IDisposable BeginScope<TState>(TState state) where TState : notnull
        {
            _depth++;
            return new Scope(this);
        }

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Lines.Add($"{_depth} {logLevel} {MaskDuration(formatter(state, exception))}");

        private sealed class Scope : IDisposable
        {
            private readonly ListLogger _logger;

            public Scope(ListLogger logger)
            {
                _logger = logger;
            }

            public void Dispose() => _logger._depth--;
        }
    }
}
