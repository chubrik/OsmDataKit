namespace OsmDataKit.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;
using OsmSharp;

[TestClass]
public class MemberRoleTests
{
    private static readonly NodeObject _node = new(1, 1d, 1d);

    [TestMethod]
    public void RoleIsKept()
    {
        Assert.AreEqual("outer", new RelationMemberRef(OsmGeoType.Way, 10, "outer").Role);
        Assert.AreEqual("outer", new RelationMemberRef(new RelationMember(10, "outer", OsmGeoType.Way)).Role);
        Assert.AreEqual("outer", new RelationMemberObject(_node, "outer").Role);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" ")]
    public void EmptyRoleIsNull(string? role)
    {
        Assert.IsNull(new RelationMemberRef(OsmGeoType.Way, 10, role).Role);
        Assert.IsNull(new RelationMemberRef(new RelationMember(10, role, OsmGeoType.Way)).Role);
        Assert.IsNull(new RelationMemberObject(_node, role).Role);
    }
}
