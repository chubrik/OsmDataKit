namespace OsmDataKit.Internal;

using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

internal sealed class CacheProvider
{
    private static readonly JsonSerializerOptions _options =
        new() { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };

    private const int _flushThreshold = 64 * 1024;

    private static readonly NodeObjectConverter _nodeConverter = new();
    private static readonly WayObjectConverter _wayConverter = new();
    private static readonly RelationObjectConverter _relationConverter = new();

    private readonly string _directory;
    private readonly ILogger _logger;

    public CacheProvider(string directory, ILogger logger)
    {
        _directory = directory;
        _logger = logger;
    }

    public bool Has(string cacheName) => File.Exists(CachePath(cacheName));

    public void Delete(string cacheName) => File.Delete(CachePath(cacheName));

    public GeoContext Get(string cacheName)
    {
        var path = CachePath(cacheName);

        return _logger.Timed(LogLevel.Information, $"Read cache file \"{path}\"", () =>
        {
            using var stream = File.OpenRead(path);
            var context = JsonSerializer.Deserialize<GeoContext>(stream, _options);

            if (context == null)
                throw new InvalidOperationException(
                    $"Wrong cache content \"{path}\"");

            return context;
        });
    }

    public void Put(string cacheName, GeoContext context)
    {
        var path = CachePath(cacheName);

        _logger.Timed(LogLevel.Information, $"Write cache file \"{path}\"", () =>
        {
            var dirPath = Path.GetDirectoryName(Path.GetFullPath(path))!;

            if (!Directory.Exists(dirPath))
            {
                _logger.LogDebug("Create directory \"{Path}\"", dirPath);
                Directory.CreateDirectory(dirPath);
            }

            // An interrupted write must not leave a broken cache file
            var tempPath = path + ".tmp";

            try
            {
                using (var stream = File.Create(tempPath))
                    WriteJson(stream, context);

                if (File.Exists(path))
                {
                    _logger.LogDebug("Delete previous cache file");
                    File.Delete(path);
                }

                File.Move(tempPath, path);
            }
            catch
            {
                File.Delete(tempPath);
                throw;
            }
        });
    }

    private static void WriteJson(Stream stream, GeoContext context)
    {
        using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Encoder = _options.Encoder });

        writer.WriteStartObject();
        WriteArray(writer, "Nodes", context.Nodes.Values, i => _nodeConverter.Write(writer, i, _options));
        WriteArray(writer, "Ways", context.Ways.Values, i => _wayConverter.Write(writer, i, _options));
        WriteArray(writer, "Relations", context.Relations.Values, i => _relationConverter.Write(writer, i, _options));
        WriteArray(writer, "MissingNodeIds", context.MissingNodeIds, writer.WriteNumberValue);
        WriteArray(writer, "MissingWayIds", context.MissingWayIds, writer.WriteNumberValue);
        WriteArray(writer, "MissingRelationIds", context.MissingRelationIds, writer.WriteNumberValue);
        writer.WriteEndObject();
    }

    private static void WriteArray<T>(Utf8JsonWriter writer, string name, IEnumerable<T> items, Action<T> writeItem)
    {
        writer.WriteStartArray(name);

        foreach (var item in items)
        {
            writeItem(item);

            if (writer.BytesPending >= _flushThreshold)
                writer.Flush();
        }

        writer.WriteEndArray();
    }

    private string CachePath(string cacheName) =>
        Path.Combine(_directory, cacheName + ".json");
}
