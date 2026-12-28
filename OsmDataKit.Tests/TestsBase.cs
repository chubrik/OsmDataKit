namespace OsmDataKit.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using OsmDataKit.Logging;
using System;
using System.IO;

public abstract class TestsBase
{
    protected static readonly string PbfPath = Path.Combine("..", "..", "..", "App_Data", "antarctica.osm.pbf");

    protected OsmLoader Loader { get; private set; } = null!;

    [TestInitialize]
    public void BaseInitialize()
    {
        Loader = new OsmLoader(Path.Combine("$osm-cache", $"{DateTimeOffset.Now:yyyy-MM-dd--HH-mm-ss}"), new OsmConsoleLogger());
    }
}
