namespace OsmDataKit.Tests;

using OsmSharp;
using OsmSharp.Streams;
using OsmSharp.Tags;
using System;
using System.IO;

internal static class SyntheticPbf
{
    public static string Create(params OsmGeo[] geos)
    {
        // PBF writer requires all the metadata to be specified
        foreach (var geo in geos)
        {
            geo.Version = 1;
            geo.ChangeSetId = 1;
            geo.UserId = 1;
            geo.UserName = "test";
            geo.TimeStamp = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            geo.Visible = true;
            geo.Tags ??= new TagsCollection();
        }

        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.osm.pbf");

        using var stream = File.Create(path);
        var target = new PBFOsmStreamTarget(stream);
        target.RegisterSource(geos);
        target.Pull();

        return path;
    }
}
