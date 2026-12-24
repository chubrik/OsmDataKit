namespace OsmDataKit.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using OsmDataKit.Logging;
using OsmSharp;
using System;
using System.Collections.Generic;
using System.IO;

[TestClass]
public class ArgumentsTests
{
    private const string PbfPath = "none.osm.pbf";
    private const string CacheName = "cache";

    private static readonly GeoRequest _request = new();
    private static readonly Func<OsmGeo, bool> _filter = _ => true;

    private static readonly (string paramName, Action action)[] _nullArguments =
    {
        ("pbfPath", () => OsmService.ValidateSource(null!)),

        ("pbfPath", () => OsmService.LoadObjects(null!, _filter)),
        ("pbfPath", () => OsmService.LoadObjects(null!, _request)),
        ("pbfPath", () => OsmService.LoadObjects(null!, CacheName, _filter)),
        ("pbfPath", () => OsmService.LoadObjects(null!, CacheName, _request)),
        ("cacheName", () => OsmService.LoadObjects(PbfPath, null!, _filter)),
        ("cacheName", () => OsmService.LoadObjects(PbfPath, null!, _request)),
        ("filter", () => OsmService.LoadObjects(PbfPath, (Func<OsmGeo, bool>)null!)),
        ("filter", () => OsmService.LoadObjects(PbfPath, CacheName, (Func<OsmGeo, bool>)null!)),
        ("request", () => OsmService.LoadObjects(PbfPath, (GeoRequest)null!)),
        ("request", () => OsmService.LoadObjects(PbfPath, CacheName, (GeoRequest)null!)),

        ("pbfPath", () => OsmService.LoadCompleteObjects(null!, _filter)),
        ("pbfPath", () => OsmService.LoadCompleteObjects(null!, _request)),
        ("pbfPath", () => OsmService.LoadCompleteObjects(null!, CacheName, _filter)),
        ("pbfPath", () => OsmService.LoadCompleteObjects(null!, CacheName, _request)),
        ("cacheName", () => OsmService.LoadCompleteObjects(PbfPath, null!, _filter)),
        ("cacheName", () => OsmService.LoadCompleteObjects(PbfPath, null!, _request)),
        ("filter", () => OsmService.LoadCompleteObjects(PbfPath, (Func<OsmGeo, bool>)null!)),
        ("filter", () => OsmService.LoadCompleteObjects(PbfPath, CacheName, (Func<OsmGeo, bool>)null!)),
        ("request", () => OsmService.LoadCompleteObjects(PbfPath, (GeoRequest)null!)),
        ("request", () => OsmService.LoadCompleteObjects(PbfPath, CacheName, (GeoRequest)null!)),

        ("node", () => new NodeObject(null!)),
        ("way", () => new WayObject(null!)),
        ("nodes", () => new WayObject(1, (IReadOnlyList<NodeObject>)null!)),
        ("nodeIds", () => new WayObject(1, (IReadOnlyList<long>)null!)),
        ("relation", () => new RelationObject(null!)),
        ("members", () => new RelationObject(1, (IReadOnlyList<RelationMemberObject>)null!)),
        ("memberInfos", () => new RelationObject(1, (IReadOnlyList<RelationMemberInfo>)null!)),
        ("member", () => new RelationMemberInfo(null!)),
        ("geo", () => new RelationMemberObject(null!, "role")),
        ("key", () => new NodeObject(1, 1f, 1f).SetTag(null!, "value")),
        ("value", () => new NodeObject(1, 1f, 1f).SetTag("key", null!)),

        ("completeGeos", () => ((CompleteGeoObjects)null!).RootObjects()),
        ("completeGeos", () => ((CompleteGeoObjects)null!).AllNodes()),
        ("completeGeos", () => ((CompleteGeoObjects)null!).AllWays()),
        ("completeGeos", () => ((CompleteGeoObjects)null!).AllRelations()),
        ("completeGeos", () => ((CompleteGeoObjects)null!).AllObjects()),
        ("geo", () => ((GeoObject)null!).CenterLocation()),
        ("geo", () => ((GeoObject)null!).IsComplete()),
        ("locations", () => ((IEnumerable<Location>)null!).CenterLocation()),
        ("members", () => ((IEnumerable<RelationMemberObject>)null!).Nodes()),
        ("members", () => ((IEnumerable<RelationMemberObject>)null!).Ways()),
        ("members", () => ((IEnumerable<RelationMemberObject>)null!).Relations()),
        ("relation", () => ((RelationObject)null!).AllChildNodes()),
        ("relation", () => ((RelationObject)null!).AllChildWays()),
        ("relation", () => ((RelationObject)null!).AllChildRelations()),
        ("relation", () => ((RelationObject)null!).IsComplete()),

        ("action", () => Logger.Info("message", (Action)null!)),
        ("action", () => Logger.Info("message", (Func<int>)null!)),
        ("action", () => Logger.Success("message", (Action)null!)),
        ("action", () => Logger.Success("message", (Func<int>)null!)),
    };

    private static readonly (string paramName, Action action)[] _emptyArguments =
    {
        ("cacheName", () => OsmService.LoadObjects(PbfPath, "", _filter)),
        ("cacheName", () => OsmService.LoadObjects(PbfPath, " ", _request)),
        ("cacheName", () => OsmService.LoadCompleteObjects(PbfPath, "", _filter)),
        ("cacheName", () => OsmService.LoadCompleteObjects(PbfPath, " ", _request)),
        ("nodes", () => new WayObject(1, new NodeObject[0])),
        ("members", () => new RelationObject(1, new RelationMemberObject[0])),
        ("locations", () => new Location[0].CenterLocation()),
    };

    private static readonly (string paramName, Action action)[] _outOfRangeArguments =
    {
        ("stepLimit", () => OsmService.LoadCompleteObjects(PbfPath, _filter, stepLimit: 0)),
        ("stepLimit", () => OsmService.LoadCompleteObjects(PbfPath, _request, stepLimit: -1)),
        ("stepLimit", () => OsmService.LoadCompleteObjects(PbfPath, CacheName, _filter, stepLimit: 0)),
        ("stepLimit", () => OsmService.LoadCompleteObjects(PbfPath, CacheName, _request, stepLimit: 0)),
        ("id", () => new NodeObject(0, 1f, 1f)),
        ("id", () => new RelationMemberInfo(OsmGeoType.Node, 0, "role")),
    };

    [TestMethod]
    public void NullArgumentsAreRejected() => AssertRejected<ArgumentNullException>(_nullArguments);

    [TestMethod]
    public void EmptyArgumentsAreRejected() => AssertRejected<ArgumentException>(_emptyArguments);

    [TestMethod]
    public void OutOfRangeArgumentsAreRejected() => AssertRejected<ArgumentOutOfRangeException>(_outOfRangeArguments);

    // Arguments must be validated before any work is started and logged
    private static void AssertRejected<T>((string paramName, Action action)[] cases) where T : ArgumentException
    {
        var errors = new List<string>();
        var consoleOut = Console.Out;

        for (var i = 0; i < cases.Length; i++)
        {
            var (paramName, action) = cases[i];
            var log = new StringWriter();
            Console.SetOut(log);

            try
            {
                action();
                errors.Add($"#{i} ({paramName}): no exception");
            }
            catch (Exception exception)
            {
                if (exception.GetType() != typeof(T))
                    errors.Add($"#{i} ({paramName}): {exception.GetType().Name}");
                else
                if (((ArgumentException)exception).ParamName != paramName)
                    errors.Add($"#{i} ({paramName}): ParamName is \"{((ArgumentException)exception).ParamName}\"");
                else
                if (log.ToString().Length > 0)
                    errors.Add($"#{i} ({paramName}): logged before validation");
            }
            finally
            {
                Console.SetOut(consoleOut);
            }
        }

        Assert.AreEqual(0, errors.Count, "\n" + string.Join("\n", errors));
    }
}
