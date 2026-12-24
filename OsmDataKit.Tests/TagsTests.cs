namespace OsmDataKit.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using OsmSharp;
using OsmSharp.Tags;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;

[TestClass]
public class TagsTests
{
    private static readonly OsmLoader _loader = new();

    [TestMethod]
    public void ObjectsWithoutTagsHaveEmptyTags()
    {
        var created = new NodeObject(1, 1f, 1f);
        var createdFromEmpty = new NodeObject(2, 1f, 1f, new Dictionary<string, string>());
        var loaded = Load(new Node { Id = 3, Latitude = 1, Longitude = 1 });

        Assert.AreEqual(0, created.Tags.Count);
        Assert.AreEqual(0, createdFromEmpty.Tags.Count);
        Assert.AreEqual(0, loaded.Tags.Count);
        Assert.IsFalse(loaded.Tags.TryGetValue("name", out _));
    }

    [TestMethod]
    public void SetTagDoesNotAffectOtherObjectsWithoutTags()
    {
        var first = new NodeObject(1, 1f, 1f);
        var second = new NodeObject(2, 1f, 1f);

        first.SetTag("name", "first");

        Assert.AreEqual("first", first.Tags["name"]);
        Assert.AreEqual(0, second.Tags.Count);
        Assert.AreEqual(0, new NodeObject(3, 1f, 1f).Tags.Count);
    }

    [TestMethod]
    public void SetTagAddsAndReplacesTagsOfLoadedObject()
    {
        var node = Load(new Node { Id = 1, Latitude = 1, Longitude = 1, Tags = new TagsCollection(new Tag("name", "old")) });

        node.SetTag("name", "new");
        node.SetTag("place", "city");

        Assert.AreEqual(2, node.Tags.Count);
        Assert.AreEqual("new", node.Tags["name"]);
        Assert.AreEqual("city", node.Tags["place"]);
    }

    [TestMethod]
    public void SetTagDoesNotChangeReadOnlySource()
    {
        var source = new ReadOnlyDictionary<string, string>(new Dictionary<string, string> { ["name"] = "old" });
        var node = new NodeObject(1, 1f, 1f, source);

        node.SetTag("name", "new");
        node.SetTag("place", "city");

        Assert.AreEqual("new", node.Tags["name"]);
        Assert.AreEqual("city", node.Tags["place"]);
        Assert.AreEqual(1, source.Count);
        Assert.AreEqual("old", source["name"]);
    }

    [TestMethod]
    public void TagsOfOneObjectCanBePassedToAnother()
    {
        var node = new NodeObject(1, 1f, 1f);
        var source = new WayObject(10, new[] { node });
        source.SetTag("name", "river");

        var copy = new WayObject(11, new[] { node }, source.Tags);
        var copyOfEmpty = new WayObject(12, new[] { node }, node.Tags);

        Assert.AreEqual("river", copy.Tags["name"]);
        Assert.AreEqual(0, copyOfEmpty.Tags.Count);
    }

    private static NodeObject Load(Node node)
    {
        var pbfPath = SyntheticPbf.Create(node);

        try
        {
            return _loader.LoadObjects(pbfPath, _ => true).Nodes.Single();
        }
        finally
        {
            File.Delete(pbfPath);
        }
    }
}
