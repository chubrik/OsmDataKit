namespace OsmDataKit;

using OsmDataKit.Internal;
using OsmSharp;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

/// <summary>
/// The base class of a node, a way and a relation.
/// </summary>
public abstract class GeoObject
{
    /// <summary>
    /// The type of the object.
    /// </summary>
    public abstract OsmGeoType Type { get; }

    /// <summary>
    /// The OSM ID of the object.
    /// </summary>
    public long Id { get; }

    /// <summary>
    /// The tags of the object. Empty if there are none.
    /// </summary>
    public IReadOnlyDictionary<string, string> Tags { get; private set; }

    /// <summary>
    /// The address of the object on openstreetmap.org.
    /// </summary>
    public string Url => $"https://www.openstreetmap.org/{Type.ToString().ToLowerInvariant()}/{Id}";

    /// <summary>
    /// Tells whether all the nested objects are loaded, at any depth.
    /// </summary>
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
        Guard.NotNull(osmGeo);

        Id = osmGeo.Id!.Value;

        Tags = osmGeo.Tags?.Count > 0
            ? osmGeo.Tags.ToDictionary(i => i.Key, i => i.Value)
            : _noTags;
    }

    /// <summary>
    /// Adds a tag or replaces its value.
    /// </summary>
    public void SetTag(string key, string value)
    {
        Guard.NotNull(key);
        Guard.NotNull(value);

        if (Tags is not Dictionary<string, string> tags)
        {
            tags = new Dictionary<string, string>(Tags.Count + 1);

            foreach (var pair in Tags)
                tags.Add(pair.Key, pair.Value);

            Tags = tags;
        }

        tags[key] = value;
    }

    private static readonly string[] _nameTags = ["name:en", "int_name", "name", "name:ru"];

    /// <summary>
    /// The function used by <see cref="ToString"/>. By default, it returns the first letter of the type with the ID,
    /// and the name if there is one: "R1124039 - Monaco".
    /// </summary>
    public static Func<GeoObject, string> StringFormatter
    {
        get;
        set => field = Guard.NotNull(value);
    }
    = geo =>
    {
        var attr = geo.Type.ToString()[0] + geo.Id.ToString();

        foreach (var nameTag in _nameTags)
            if (geo.Tags.TryGetValue(nameTag, out var name) && !string.IsNullOrWhiteSpace(name))
                return attr + " - " + name.Trim();

        return attr;
    };

    /// <inheritdoc/>
    public override string ToString() => StringFormatter(this);
}
