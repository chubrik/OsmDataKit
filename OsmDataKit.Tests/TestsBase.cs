namespace OsmDataKit.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using OsmDataKit.Logging;
using System;
using System.IO;

public abstract class TestsBase
{
    private static readonly string _pbfPath = Path.Combine("..", "..", "..", "App_Data", "antarctica.osm.pbf");

    // The file is too large for the repository, so the tests that need it are skipped without it
    protected static string PbfPath
    {
        get
        {
            if (!File.Exists(_pbfPath))
                Assert.Inconclusive($"The test needs the file \"{Path.GetFullPath(_pbfPath)}\"");

            return _pbfPath;
        }
    }

    protected OsmLoader Loader { get; private set; } = null!;

    [TestInitialize]
    public void BaseInitialize()
    {
        Loader = new OsmLoader(Path.Combine("$osm-cache", $"{DateTimeOffset.Now:yyyy-MM-dd--HH-mm-ss}"), new OsmConsoleLogger());
    }
}
