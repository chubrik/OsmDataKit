namespace OsmDataKit;

using OsmDataKit.Internal;
using OsmSharp;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

public abstract class GeoObject
{
    public abstract OsmGeoType Type { get; }

    public long Id { get; }

    public IReadOnlyDictionary<string, string> Tags { get; private set; }

    public string Url => $"https://www.openstreetmap.org/{Type.ToString().ToLower()}/{Id}";

    public abstract bool IsFullyLoaded();

    // Most objects have no tags, so all of them share a single empty instance
    private static readonly IReadOnlyDictionary<string, string> _noTags =
        new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(0));

    private protected GeoObject(long id, IReadOnlyDictionary<string, string>? tags)
    {
        if (id <= 0)
            throw new ArgumentOutOfRangeException(nameof(id));

        Id = id;
        Tags = tags?.Count > 0 ? tags : _noTags;
    }

    private protected GeoObject(OsmGeo osmGeo)
    {
        Guard.NotNull(osmGeo, nameof(osmGeo));

        Id = osmGeo.Id!.Value;

        Tags = osmGeo.Tags?.Count > 0
            ? osmGeo.Tags.ToDictionary(i => i.Key, i => i.Value)
            : _noTags;
    }

    public void SetTag(string key, string value)
    {
        Guard.NotNull(key, nameof(key));
        Guard.NotNull(value, nameof(value));

        if (Tags is not Dictionary<string, string> tags)
        {
            tags = new Dictionary<string, string>(Tags.Count + 1);

            foreach (var pair in Tags)
                tags.Add(pair.Key, pair.Value);

            Tags = tags;
        }

        tags[key] = value;
    }

    private static readonly string[] _nameTags = new[] { "name:en", "int_name", "name", "name:ru" };

    public static Func<GeoObject, string> StringFormatter
    {
        get;
        set => field = Guard.NotNull(value, nameof(value));
    }
    = geo =>
    {
        var attr = geo.Type.ToString()[0] + geo.Id.ToString();

        foreach (var nameTag in _nameTags)
            if (geo.Tags.TryGetValue(nameTag, out var name) && !string.IsNullOrWhiteSpace(name))
                return attr + " - " + name.Trim();

        return attr;
    };

    public override string ToString() => StringFormatter(this);
}
