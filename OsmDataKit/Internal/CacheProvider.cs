namespace OsmDataKit.Internal;

using OsmDataKit.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

internal static class CacheProvider
{
    private static readonly JsonSerializerOptions _options =
        new() { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };

    private const int _flushThreshold = 64 * 1024;

    private static readonly NodeObjectConverter _nodeConverter = new();
    private static readonly WayObjectConverter _wayConverter = new();
    private static readonly RelationObjectConverter _relationConverter = new();

    public static bool Has(string cacheName) => File.Exists(CachePath(cacheName));

    public static void Delete(string cacheName) => File.Delete(CachePath(cacheName));

    public static GeoContext Get(string cacheName)
    {
        var path = CachePath(cacheName);

        return Logger.Info($"Read cache file \"{path}\"", () =>
        {
            if (path == null)
                throw new ArgumentNullException(nameof(path));

            using var stream = File.OpenRead(path);
            var context = JsonSerializer.Deserialize<GeoContext>(stream, _options);

            if (context == null)
                throw new InvalidOperationException(
                    $"Wrong cache content \"{path}\"");

            return context;
        });
    }

    public static void Put(string cacheName, GeoContext context)
    {
        var path = CachePath(cacheName);

        Logger.Info($"Write cache file \"{path}\"", () =>
        {
            if (path == null)
                throw new ArgumentNullException(nameof(path));

            if (context == null)
                throw new ArgumentNullException(nameof(context));

            var dirPath = Path.GetFullPath(path + @"\..");

            if (!Directory.Exists(dirPath))
            {
                Logger.Debug($"Create directory \"{dirPath}\"");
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
                    Logger.Debug("Delete previous cache file");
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
        WriteArray(writer, "MissedNodeIds", context.MissedNodeIds, writer.WriteNumberValue);
        WriteArray(writer, "MissedWayIds", context.MissedWayIds, writer.WriteNumberValue);
        WriteArray(writer, "MissedRelationIds", context.MissedRelationIds, writer.WriteNumberValue);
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

    private static string CachePath(string cacheName) =>
        @$"{OsmService.CacheDirectory}\{cacheName}.json";
}
