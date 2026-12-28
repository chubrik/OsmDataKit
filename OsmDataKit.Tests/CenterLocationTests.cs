namespace OsmDataKit.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;

[TestClass]
public class CenterLocationTests
{
    [TestMethod]
    public void CenterOfBoundingBoxIsReturned()
    {
        AssertCenter(15, 30, (10, 20), (20, 40), (12, 25));
        AssertCenter(-15, -30, (-10, -20), (-20, -40));
        AssertCenter(0, 0, (-90, -90), (90, 90));
    }

    [TestMethod]
    public void SingleLocationIsItsOwnCenter()
    {
        AssertCenter(53.9045398, 27.561482, (53.9045398, 27.561482));
        AssertCenter(-12.5, -180, (-12.5, -180));
    }

    [TestMethod]
    public void RangeMayCrossThe180thMeridian()
    {
        AssertCenter(15, -175, (10, 170), (20, -160));
        AssertCenter(0, 175, (0, 160), (0, -170));
        AssertCenter(0, 179.5, (0, 179), (0, 180));
        AssertCenter(0, -179.5, (0, -179), (0, -180));

        // Chukotka
        AssertCenter(66, 173.5, (62, 157.5), (70, -170.5), (65, 180), (64, -180), (69, 170));

        Assert.AreEqual(180, Math.Abs(Center((0, 179), (0, -179)).Longitude));
    }

    [TestMethod]
    public void NarrowerRangeIsUsedForObjectWiderThanHalfOfTheGlobe()
    {
        // The usual range from -60 to 180 is 240 degrees, the moved one from 100 to 300 is 200 degrees
        AssertCenter(0, -160, (0, 100), (0, 180), (0, -60));

        // The usual range from -100 to 100 is 200 degrees, the moved one from 0 to 260 is 260 degrees
        AssertCenter(0, 0, (0, -100), (0, 0), (0, 100));
    }

    [TestMethod]
    public void UsualRangeIsPreferredForOppositeLocations()
    {
        AssertCenter(0, 0, (0, -90), (0, 90));
        AssertCenter(0, 90, (0, 0), (0, 180));
    }

    [TestMethod]
    public void CenterOfObjectsCrossesThe180thMeridian()
    {
        var nodes = new[] { new NodeObject(1, 10d, 170d), new NodeObject(2, 20d, -160d) };
        var way = new WayObject(10, nodes);
        var relation = new RelationObject(20, [new RelationMemberObject(way, "outer")]);

        Assert.AreEqual(new Location(15, -175), way.CenterLocation());
        Assert.AreEqual(new Location(15, -175), relation.CenterLocation());
        Assert.AreEqual(new Location(10, 170), nodes[0].CenterLocation());
    }

    private static Location Center(params (double lat, double lng)[] locations) =>
        locations.Select(i => new Location(i.lat, i.lng)).CenterLocation();

    private static void AssertCenter(double lat, double lng, params (double lat, double lng)[] locations) =>
        Assert.AreEqual(new Location(lat, lng), Center(locations));
}
