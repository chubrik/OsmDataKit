namespace OsmDataKit;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using OsmDataKit.Internal;
using OsmSharp;
using OsmSharp.Streams;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

/// <summary>
/// Loads geo objects from an OSM PBF file.
/// </summary>
public sealed class OsmLoader
{
    private const string _defaultCacheDirectory = "$osm-cache";

    private readonly ILogger _logger;
    private readonly CacheProvider _cache;

    /// <summary>
    /// The directory of the cache files.
    /// </summary>
    public string CacheDirectory { get; }

    /// <summary>
    /// Creates a loader.
    /// </summary>
    /// <param name="cacheDirectory">
    /// The directory for the cache files. By default, "$osm-cache" in the current directory.
    /// </param>
    /// <param name="logger">The logger for the progress messages. By default, nothing is logged.</param>
    public OsmLoader(string? cacheDirectory = null, ILogger? logger = null)
    {
        CacheDirectory = cacheDirectory != null
            ? Guard.NotNullOrWhiteSpace(cacheDirectory)
            : _defaultCacheDirectory;

        _logger = logger ?? NullLogger.Instance;
        _cache = new CacheProvider(CacheDirectory, _logger);
    }

    #region Validate

    /// <summary>
    /// Reads the whole file and logs the number of its entries and the problems found:
    /// unsorted entries, entries without an ID or with a repeated ID, ways without nodes,
    /// relations without members or with members without a role.
    /// </summary>
    /// <param name="sourcePath">The path to the OSM PBF file.</param>
    /// <param name="cancellationToken">The token to cancel the operation.</param>
    /// <exception cref="OperationCanceledException">The operation was canceled.</exception>
    public void ValidateSource(string sourcePath, CancellationToken cancellationToken = default)
    {
        Guard.NotNull(sourcePath);

        _logger.Timed(LogLevel.Information, $"Validate OSM source \"{sourcePath}\"", () =>
        {
            var prevType = OsmGeoType.Node;
            long? prevId = 0;
            long thisCount = 0;
            long totalCount = 0;
            var noIdCount = 0;
            var duplicateCount = 0;
            var wayNoNodesCount = 0;
            var relNoMembersCount = 0;
            var relNoRoleCount = 0;

            using (var stream = File.OpenRead(sourcePath))
            {
                var source = new PBFOsmStreamSource(stream);

                foreach (var osmGeo in source)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    totalCount++;

                    if (osmGeo.Type > prevType)
                    {
                        _logger.LogInformation("{Count} {Type}s found", thisCount, prevType.ToString().ToLowerInvariant());
                        thisCount = 0;
                        prevType = osmGeo.Type;
                        prevId = 0;
                    }

                    thisCount++;
                    var id = osmGeo.Id;

                    if (id != null)
                    {
                        if (osmGeo.Type < prevType || id < prevId)
                            _logger.LogWarning(
                                "Entries are not sorted: was {PrevType}-{PrevId}, then {Type}-{Id}",
                                prevType, prevId, osmGeo.Type, id);
                        else
                        if (id == prevId)
                            duplicateCount++;

                        prevId = id;
                    }
                    else
                        noIdCount++;

                    if (osmGeo.Type == OsmGeoType.Way)
                    {
                        if (((Way)osmGeo).Nodes.Length == 0)
                            wayNoNodesCount++;
                    }
                    else
                    if (osmGeo.Type == OsmGeoType.Relation)
                    {
                        var members = ((Relation)osmGeo).Members;

                        if (members.Length == 0)
                            relNoMembersCount++;
                        else
                        if (members.Any(i => string.IsNullOrWhiteSpace(i.Role)))
                            relNoRoleCount++;
                    }
                }
            }

            _logger.LogInformation("{Count} {Type}s found", thisCount, prevType.ToString().ToLowerInvariant());
            _logger.LogInformation("{Count} total entries", totalCount);

            if (noIdCount > 0)
                _logger.LogWarning("{Count} entries have no ID", noIdCount);

            if (duplicateCount > 0)
                _logger.LogWarning("{Count} entries have a repeated ID", duplicateCount);

            if (wayNoNodesCount > 0)
                _logger.LogWarning("{Count} ways have no nodes", wayNoNodesCount);

            if (relNoMembersCount > 0)
                _logger.LogWarning("{Count} relations have no members", relNoMembersCount);

            if (relNoRoleCount > 0)
                _logger.LogWarning("{Count} relations have members without a role", relNoRoleCount);
        });
    }

    #endregion

    #region Load objects

    /// <summary>
    /// Loads the elementary geo objects accepted by the filter.
    /// The objects are not linked to each other: the references to nested objects are in
    /// <see cref="WayObject.MissingNodeIds"/> and <see cref="RelationObject.MissingMembers"/>.
    /// </summary>
    /// <param name="sourcePath">The path to the OSM PBF file.</param>
    /// <param name="filter">The function that tells whether to load the entry of the file.</param>
    /// <param name="cancellationToken">The token to cancel the operation.</param>
    /// <returns>The loaded objects.</returns>
    /// <exception cref="OperationCanceledException">The operation was canceled.</exception>
    public GeoObjects LoadObjects(
        string sourcePath, Func<OsmGeo, bool> filter, CancellationToken cancellationToken = default)
    {
        Guard.NotNull(sourcePath);
        Guard.NotNull(filter);

        return new(Load(sourcePath, cacheName: null, filter, loadAllRelations: false, cancellationToken));
    }

    /// <summary>
    /// Loads the elementary geo objects accepted by the filter.
    /// The objects are not linked to each other: the references to nested objects are in
    /// <see cref="WayObject.MissingNodeIds"/> and <see cref="RelationObject.MissingMembers"/>.
    /// The result is cached: the next call with the same <paramref name="cacheName"/>
    /// reads it from the cache without loading.
    /// </summary>
    /// <param name="sourcePath">The path to the OSM PBF file.</param>
    /// <param name="cacheName">
    /// The name of the cache file, without extension. The cache knows nothing about the request,
    /// so use a new name for a new request.
    /// </param>
    /// <param name="filter">The function that tells whether to load the entry of the file.</param>
    /// <param name="cancellationToken">The token to cancel the operation.</param>
    /// <returns>The loaded objects.</returns>
    /// <exception cref="OperationCanceledException">The operation was canceled.</exception>
    public GeoObjects LoadObjects(
        string sourcePath, string cacheName, Func<OsmGeo, bool> filter, CancellationToken cancellationToken = default)
    {
        Guard.NotNull(sourcePath);
        Guard.NotNullOrWhiteSpace(cacheName);
        Guard.NotNull(filter);

        return new(Load(sourcePath, cacheName, filter, loadAllRelations: false, cancellationToken));
    }

    private GeoContext Load(
        string sourcePath, string? cacheName, Func<OsmGeo, bool> filter, bool loadAllRelations,
        CancellationToken cancellationToken)
    {
        return _logger.Timed(LogLevel.Information, $"Load geo objects \"{sourcePath}\"", () =>
        {
            var useCache = cacheName != null;

            if (useCache && _cache.Has(cacheName!))
                return _cache.Get(cacheName!);

            var loadedNodes = new Dictionary<long, NodeObject>();
            var loadedWays = new Dictionary<long, WayObject>();
            var loadedRelations = new Dictionary<long, RelationObject>();
            var allRelations = loadAllRelations ? new Dictionary<long, RelationObject>() : null;
            var duplicateCount = 0;

            using (var stream = File.OpenRead(sourcePath))
            {
                var source = new PBFOsmStreamSource(stream);

                foreach (var osmGeo in source)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var id = osmGeo.Id!.Value;

                    switch (osmGeo.Type)
                    {
                        case OsmGeoType.Node:

                            if (filter(osmGeo))
                            {
                                if (loadedNodes.ContainsKey(id))
                                    duplicateCount++;
                                else
                                    loadedNodes.Add(id, new NodeObject((Node)osmGeo));
                            }

                            break;

                        case OsmGeoType.Way:

                            if (filter(osmGeo))
                            {
                                if (loadedWays.ContainsKey(id))
                                    duplicateCount++;
                                else
                                    loadedWays.Add(id, new WayObject((Way)osmGeo));
                            }

                            break;

                        case OsmGeoType.Relation:
                            RelationObject? relation = null;

                            if (loadAllRelations)
                            {
                                if (allRelations!.ContainsKey(id))
                                {
                                    duplicateCount++;
                                    break;
                                }

                                allRelations.Add(id, relation = new RelationObject((Relation)osmGeo));
                            }

                            if (filter(osmGeo))
                            {
                                if (loadedRelations.ContainsKey(id))
                                    duplicateCount++;
                                else
                                    loadedRelations.Add(id, relation ?? new RelationObject((Relation)osmGeo));
                            }

                            break;

                        default:
                            throw new InvalidOperationException();
                    }
                }
            }

            LogDuplicates(duplicateCount);

            _logger.LogInformation(
                "Loaded: {Nodes} nodes, {Ways} ways, {Relations} relations",
                loadedNodes.Count, loadedWays.Count, loadedRelations.Count);

            var context = new GeoContext
            {
                Nodes = loadedNodes,
                Ways = loadedWays,
                Relations = loadedRelations
            };

            if (loadAllRelations)
                FilterAllRelations(context, allRelations!);

            if (useCache)
                _cache.Put(cacheName!, context);

            return context;
        });
    }

    /// <summary>
    /// Loads the elementary geo objects by their IDs.
    /// The objects are not linked to each other: the references to nested objects are in
    /// <see cref="WayObject.MissingNodeIds"/> and <see cref="RelationObject.MissingMembers"/>.
    /// </summary>
    /// <param name="sourcePath">The path to the OSM PBF file.</param>
    /// <param name="request">The IDs of the objects to load.</param>
    /// <param name="cancellationToken">The token to cancel the operation.</param>
    /// <returns>The loaded objects and the IDs of the requested objects not found in the file.</returns>
    /// <exception cref="OperationCanceledException">The operation was canceled.</exception>
    public GeoObjects LoadObjects(
        string sourcePath, GeoRequest request, CancellationToken cancellationToken = default)
    {
        Guard.NotNull(sourcePath);
        Guard.NotNull(request);

        return new(Load(sourcePath, cacheName: null, request, loadAllRelations: false, cancellationToken));
    }

    /// <summary>
    /// Loads the elementary geo objects by their IDs.
    /// The objects are not linked to each other: the references to nested objects are in
    /// <see cref="WayObject.MissingNodeIds"/> and <see cref="RelationObject.MissingMembers"/>.
    /// The result is cached: the next call with the same <paramref name="cacheName"/>
    /// reads it from the cache without loading.
    /// </summary>
    /// <param name="sourcePath">The path to the OSM PBF file.</param>
    /// <param name="cacheName">
    /// The name of the cache file, without extension. The cache knows nothing about the request,
    /// so use a new name for a new request.
    /// </param>
    /// <param name="request">The IDs of the objects to load.</param>
    /// <param name="cancellationToken">The token to cancel the operation.</param>
    /// <returns>The loaded objects and the IDs of the requested objects not found in the file.</returns>
    /// <exception cref="OperationCanceledException">The operation was canceled.</exception>
    public GeoObjects LoadObjects(
        string sourcePath, string cacheName, GeoRequest request, CancellationToken cancellationToken = default)
    {
        Guard.NotNull(sourcePath);
        Guard.NotNullOrWhiteSpace(cacheName);
        Guard.NotNull(request);

        return new(Load(sourcePath, cacheName, request, loadAllRelations: false, cancellationToken));
    }

    private GeoContext Load(
        string sourcePath, string? cacheName, GeoRequest request, bool loadAllRelations,
        CancellationToken cancellationToken)
    {
        return _logger.Timed(LogLevel.Information, $"Load geo objects \"{sourcePath}\"", () =>
        {
            var useCache = cacheName != null;

            if (useCache && _cache.Has(cacheName!))
                return _cache.Get(cacheName!);

            var requestNodeIds = new HashSet<long>(request.NodeIds ?? []);
            var requestWayIds = new HashSet<long>(request.WayIds ?? []);
            var requestRelationIds = new HashSet<long>(request.RelationIds ?? []);
            var loadedNodes = new Dictionary<long, NodeObject>();
            var loadedWays = new Dictionary<long, WayObject>();
            var loadedRelations = new Dictionary<long, RelationObject>();
            var allRelations = loadAllRelations ? new Dictionary<long, RelationObject>() : null;
            List<long>? missingNodeIds = null;
            List<long>? missingWayIds = null;
            var duplicateCount = 0;

            using (var stream = File.OpenRead(sourcePath))
            {
                var source = new PBFOsmStreamSource(stream);
                var thisType = requestNodeIds.Count > 0 ? OsmGeoType.Node : requestWayIds.Count > 0 ? OsmGeoType.Way : OsmGeoType.Relation;
                var relationsNeeded = requestRelationIds.Count > 0 || loadAllRelations;
                var waysNeeded = requestWayIds.Count > 0 || !relationsNeeded;
                long id;

                while (source.MoveNext(
                    ignoreNodes: thisType > OsmGeoType.Node,
                    ignoreWays: thisType > OsmGeoType.Way || !waysNeeded,
                    ignoreRelations: false))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var osmGeo = source.Current();

                    switch (thisType)
                    {
                        case OsmGeoType.Node:

                            if (osmGeo.Type == OsmGeoType.Node)
                            {
                                id = osmGeo.Id!.Value;

                                if (requestNodeIds.Contains(id))
                                {
                                    if (loadedNodes.ContainsKey(id))
                                    {
                                        duplicateCount++;
                                        continue;
                                    }

                                    loadedNodes.Add(id, new NodeObject((Node)osmGeo));

                                    if (loadedNodes.Count < requestNodeIds.Count)
                                        continue;
                                }
                                else
                                    continue;
                            }

                            missingNodeIds = GetMissingIds("nodes", requestNodeIds, loadedNodes);

                            if (requestWayIds.Count > 0)
                            {
                                thisType = OsmGeoType.Way;
                                goto case OsmGeoType.Way;
                            }

                            if (relationsNeeded)
                            {
                                thisType = OsmGeoType.Relation;
                                goto case OsmGeoType.Relation;
                            }

                            goto Complete;

                        case OsmGeoType.Way:

                            if (osmGeo.Type < thisType)
                                continue;

                            if (osmGeo.Type == OsmGeoType.Way)
                            {
                                id = osmGeo.Id!.Value;

                                if (requestWayIds.Contains(id))
                                {
                                    if (loadedWays.ContainsKey(id))
                                    {
                                        duplicateCount++;
                                        continue;
                                    }

                                    loadedWays.Add(id, new WayObject((Way)osmGeo));

                                    if (loadedWays.Count < requestWayIds.Count)
                                        continue;
                                }
                                else
                                    continue;
                            }

                            missingWayIds = GetMissingIds("ways", requestWayIds, loadedWays);

                            if (relationsNeeded)
                            {
                                thisType = OsmGeoType.Relation;
                                goto case OsmGeoType.Relation;
                            }

                            goto Complete;

                        case OsmGeoType.Relation:

                            if (osmGeo.Type < thisType)
                                continue;

                            id = osmGeo.Id!.Value;
                            RelationObject? relation = null;

                            if (loadAllRelations)
                            {
                                if (allRelations!.ContainsKey(id))
                                {
                                    duplicateCount++;
                                    continue;
                                }

                                allRelations.Add(id, relation = new RelationObject((Relation)osmGeo));
                            }

                            if (requestRelationIds.Contains(id))
                            {
                                if (loadedRelations.ContainsKey(id))
                                {
                                    duplicateCount++;
                                    continue;
                                }

                                loadedRelations.Add(id, relation ?? new RelationObject((Relation)osmGeo));

                                if (!loadAllRelations && loadedRelations.Count == requestRelationIds.Count)
                                    goto Complete;
                            }

                            continue;

                        default:
                            throw new InvalidOperationException();
                    }
                }
            }

            Complete:

            LogDuplicates(duplicateCount);

            // The file may end before the next type is reached
            missingNodeIds ??= GetMissingIds("nodes", requestNodeIds, loadedNodes);
            missingWayIds ??= GetMissingIds("ways", requestWayIds, loadedWays);
            var missingRelationIds = GetMissingIds("relations", requestRelationIds, loadedRelations);

            var context = new GeoContext
            {
                Nodes = loadedNodes,
                Ways = loadedWays,
                Relations = loadedRelations,
                MissingNodeIds = missingNodeIds,
                MissingWayIds = missingWayIds,
                MissingRelationIds = missingRelationIds
            };

            if (loadAllRelations)
                FilterAllRelations(context, allRelations!);

            if (useCache)
                _cache.Put(cacheName!, context);

            return context;
        });
    }

    // An ID can be repeated in a history file or in a merge of overlapping extracts.
    // Only the first entry is loaded.
    private void LogDuplicates(int duplicateCount)
    {
        if (duplicateCount > 0)
            _logger.LogWarning("{Count} entries with a repeated ID skipped", duplicateCount);
    }

    private List<long> GetMissingIds<T>(string typeName, HashSet<long> requestIds, Dictionary<long, T> loaded)
    {
        var missingIds = requestIds.Where(i => !loaded.ContainsKey(i)).OrderBy(i => i).ToList();

        if (missingIds.Count == 0)
            _logger.LogInformation("{Count} {Type} loaded", loaded.Count, typeName);
        else
            _logger.LogWarning("{Count} {Type} loaded ({MissingCount} missing)", loaded.Count, typeName, missingIds.Count);

        return missingIds;
    }

    #endregion

    #region Load complete objects

    /// <summary>
    /// Loads the geo objects by their IDs together with all their nested objects:
    /// the nodes of ways and the members of relations at any depth. The file is read in several passes.
    /// </summary>
    /// <param name="sourcePath">The path to the OSM PBF file.</param>
    /// <param name="request">The IDs of the objects to load.</param>
    /// <param name="lowMemoryMode">
    /// If <see langword="true"/>, the relations of the file are not kept in memory during the first pass,
    /// at the cost of one more pass for each nesting level of relations.
    /// </param>
    /// <param name="cancellationToken">The token to cancel the operation.</param>
    /// <returns>
    /// The top-level objects with all the others nested in them,
    /// and the IDs of all the objects not found in the file.
    /// </returns>
    /// <exception cref="OperationCanceledException">The operation was canceled.</exception>
    public CompleteGeoObjects LoadCompleteObjects(
        string sourcePath, GeoRequest request, bool lowMemoryMode = false,
        CancellationToken cancellationToken = default)
    {
        Guard.NotNull(sourcePath);
        Guard.NotNull(request);

        return LoadComplete(sourcePath, cacheName: null, request, filter: null, loadAllRelations: !lowMemoryMode, cancellationToken);
    }

    /// <summary>
    /// Loads the geo objects by their IDs together with all their nested objects:
    /// the nodes of ways and the members of relations at any depth. The file is read in several passes.
    /// The result is cached: the next call with the same <paramref name="cacheName"/>
    /// reads it from the cache without loading.
    /// </summary>
    /// <param name="sourcePath">The path to the OSM PBF file.</param>
    /// <param name="cacheName">
    /// The name of the cache file, without extension. The cache knows nothing about the request,
    /// so use a new name for a new request.
    /// </param>
    /// <param name="request">The IDs of the objects to load.</param>
    /// <param name="lowMemoryMode">
    /// If <see langword="true"/>, the relations of the file are not kept in memory during the first pass,
    /// at the cost of one more pass for each nesting level of relations.
    /// </param>
    /// <param name="cancellationToken">The token to cancel the operation.</param>
    /// <returns>
    /// The top-level objects with all the others nested in them,
    /// and the IDs of all the objects not found in the file.
    /// </returns>
    /// <exception cref="OperationCanceledException">The operation was canceled.</exception>
    public CompleteGeoObjects LoadCompleteObjects(
        string sourcePath, string cacheName, GeoRequest request, bool lowMemoryMode = false,
        CancellationToken cancellationToken = default)
    {
        Guard.NotNull(sourcePath);
        Guard.NotNullOrWhiteSpace(cacheName);
        Guard.NotNull(request);

        return LoadComplete(sourcePath, cacheName, request, filter: null, loadAllRelations: !lowMemoryMode, cancellationToken);
    }

    /// <summary>
    /// Loads the geo objects accepted by the filter together with all their nested objects:
    /// the nodes of ways and the members of relations at any depth. The file is read in several passes.
    /// </summary>
    /// <param name="sourcePath">The path to the OSM PBF file.</param>
    /// <param name="filter">The function that tells whether to load the entry of the file.</param>
    /// <param name="lowMemoryMode">
    /// If <see langword="true"/>, the relations of the file are not kept in memory during the first pass,
    /// at the cost of one more pass for each nesting level of relations.
    /// </param>
    /// <param name="cancellationToken">The token to cancel the operation.</param>
    /// <returns>
    /// The top-level objects with all the others nested in them,
    /// and the IDs of all the objects not found in the file.
    /// </returns>
    /// <exception cref="OperationCanceledException">The operation was canceled.</exception>
    public CompleteGeoObjects LoadCompleteObjects(
        string sourcePath, Func<OsmGeo, bool> filter, bool lowMemoryMode = false,
        CancellationToken cancellationToken = default)
    {
        Guard.NotNull(sourcePath);
        Guard.NotNull(filter);

        return LoadComplete(sourcePath, cacheName: null, request: null, filter, loadAllRelations: !lowMemoryMode, cancellationToken);
    }

    /// <summary>
    /// Loads the geo objects accepted by the filter together with all their nested objects:
    /// the nodes of ways and the members of relations at any depth. The file is read in several passes.
    /// The result is cached: the next call with the same <paramref name="cacheName"/>
    /// reads it from the cache without loading.
    /// </summary>
    /// <param name="sourcePath">The path to the OSM PBF file.</param>
    /// <param name="cacheName">
    /// The name of the cache file, without extension. The cache knows nothing about the request,
    /// so use a new name for a new request.
    /// </param>
    /// <param name="filter">The function that tells whether to load the entry of the file.</param>
    /// <param name="lowMemoryMode">
    /// If <see langword="true"/>, the relations of the file are not kept in memory during the first pass,
    /// at the cost of one more pass for each nesting level of relations.
    /// </param>
    /// <param name="cancellationToken">The token to cancel the operation.</param>
    /// <returns>
    /// The top-level objects with all the others nested in them,
    /// and the IDs of all the objects not found in the file.
    /// </returns>
    /// <exception cref="OperationCanceledException">The operation was canceled.</exception>
    public CompleteGeoObjects LoadCompleteObjects(
        string sourcePath, string cacheName, Func<OsmGeo, bool> filter, bool lowMemoryMode = false,
        CancellationToken cancellationToken = default)
    {
        Guard.NotNull(sourcePath);
        Guard.NotNullOrWhiteSpace(cacheName);
        Guard.NotNull(filter);

        return LoadComplete(sourcePath, cacheName, request: null, filter, loadAllRelations: !lowMemoryMode, cancellationToken);
    }

    private CompleteGeoObjects LoadComplete(
        string sourcePath, string? cacheName, GeoRequest? request, Func<OsmGeo, bool>? filter, bool loadAllRelations,
        CancellationToken cancellationToken)
    {
        return _logger.Timed(LogLevel.Information, "Load complete geo objects" + (loadAllRelations ? "" : " (low memory mode)"), () =>
        {
            var useCache = cacheName != null;
            GeoContext? context = null;

            if (useCache && _cache.Has(cacheName!))
            {
                context = _cache.Get(cacheName!);
                return CompleteObjects(context);
            }

            _logger.Timed(LogLevel.Information, "Step 1", () =>
            {
                var cacheFirstStepName = CacheStepName(cacheName, 1);

                if (request != null)
                    context = Load(sourcePath, cacheFirstStepName, request, loadAllRelations, cancellationToken);
                else
                if (filter != null)
                    context = Load(sourcePath, cacheFirstStepName, filter, loadAllRelations, cancellationToken);
                else
                    throw new InvalidOperationException();
            });

            if (context == null)
                throw new InvalidOperationException();

            var doneSteps = 1;

            while (LoadStep(sourcePath, cacheName, context, doneSteps + 1, cancellationToken))
                doneSteps++;

            _logger.Timed(LogLevel.Debug, "Sort missing IDs", () =>
            {
                context.MissingNodeIds = context.MissingNodeIds.Distinct().OrderBy(i => i).ToList();
                context.MissingWayIds = context.MissingWayIds.Distinct().OrderBy(i => i).ToList();
                context.MissingRelationIds = context.MissingRelationIds.Distinct().OrderBy(i => i).ToList();
            });

            _logger.LogInformation(
                "Loaded: {Nodes} nodes, {Ways} ways, {Relations} relations",
                context.Nodes.Count, context.Ways.Count, context.Relations.Count);

            if (context.MissingNodeIds.Count > 0 || context.MissingWayIds.Count > 0 || context.MissingRelationIds.Count > 0)
                _logger.LogWarning(
                    "Missing: {Nodes} nodes, {Ways} ways, {Relations} relations",
                    context.MissingNodeIds.Count, context.MissingWayIds.Count, context.MissingRelationIds.Count);

            if (useCache)
            {
                _cache.Put(cacheName!, context);
                _logger.LogInformation("Delete {Count} intermediate cache files", doneSteps);

                for (var i = 1; i <= doneSteps; i++)
                    _cache.Delete(CacheStepName(cacheName!, i)!);
            }

            return CompleteObjects(context);
        });
    }

    private void FilterAllRelations(GeoContext context, Dictionary<long, RelationObject> allRelations)
    {
        _logger.Timed(LogLevel.Debug, "Filter all relations", () =>
        {
            var relations = context.Relations;
            var missingRelationIds = new HashSet<long>(context.MissingRelationIds);

            void proceedRelationId(long relationId)
            {
                if (relations.ContainsKey(relationId) || missingRelationIds.Contains(relationId))
                    return;

                if (allRelations.TryGetValue(relationId, out var relation))
                {
                    relations.Add(relation.Id, relation);

                    var memberRelationIds = relation.MissingMembers.Where(i => i.Type == OsmGeoType.Relation)
                                                                  .Select(i => i.Id);

                    foreach (var memberRelationId in memberRelationIds)
                        proceedRelationId(memberRelationId);
                }
                else
                    missingRelationIds.Add(relationId);
            }

            var allMemberRelationIds = relations.Values.SelectMany(i => i.MissingMembers)
                                                       .Where(i => i.Type == OsmGeoType.Relation)
                                                       .Select(i => i.Id)
                                                       .Distinct()
                                                       .ToList();

            foreach (var memberRelationId in allMemberRelationIds)
                proceedRelationId(memberRelationId);
        });
    }

    private bool LoadStep(
        string sourcePath, string? cacheName, GeoContext context, int step, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var cacheStepName = CacheStepName(cacheName, step);
        GeoRequest? request = null;

        if (cacheStepName == null || !_cache.Has(cacheStepName))
        {
            request = NextRequest(context);

            if (request == null)
                return false;
        }

        _logger.Timed(LogLevel.Information, $"Step {step}", () =>
        {
            var newContext = request != null
                ? Load(sourcePath, cacheStepName, request, loadAllRelations: false, cancellationToken)
                : _cache.Get(cacheStepName!);

            _logger.Timed(LogLevel.Debug, "Merge data", () =>
            {
                foreach (var idAndNode in newContext.Nodes)
                    context.Nodes.Add(idAndNode.Key, idAndNode.Value);

                foreach (var idAndWay in newContext.Ways)
                    context.Ways.Add(idAndWay.Key, idAndWay.Value);

                foreach (var idAndRelation in newContext.Relations)
                    context.Relations.Add(idAndRelation.Key, idAndRelation.Value);

                context.MissingNodeIds.AddRange(newContext.MissingNodeIds);
                context.MissingWayIds.AddRange(newContext.MissingWayIds);
                context.MissingRelationIds.AddRange(newContext.MissingRelationIds);
            });
        });

        return true;
    }

    private GeoRequest? NextRequest(GeoContext context)
    {
        return _logger.Timed(LogLevel.Debug, "Calculate request", () =>
        {
            var nodes = context.Nodes;
            var ways = context.Ways;
            var relations = context.Relations;
            var missingNodeIds = new HashSet<long>(context.MissingNodeIds);
            var missingWayIds = new HashSet<long>(context.MissingWayIds);
            var missingRelationIds = new HashSet<long>(context.MissingRelationIds);

            var wayNodeIds = context.Ways.Values.SelectMany(i => i.MissingNodeIds);
            var relMembers = context.Relations.Values.SelectMany(i => i.MissingMembers).ToList();
            var relNodeIds = relMembers.Where(i => i.Type == OsmGeoType.Node).Select(i => i.Id);
            var relWayIds = relMembers.Where(i => i.Type == OsmGeoType.Way).Select(i => i.Id);
            var relRelIds = relMembers.Where(i => i.Type == OsmGeoType.Relation).Select(i => i.Id);

            var needNodeIds = wayNodeIds.Concat(relNodeIds).Distinct()
                                        .Where(i => !nodes.ContainsKey(i) &&
                                                    !missingNodeIds.Contains(i)).ToList();

            var needWayIds = relWayIds.Distinct()
                                      .Where(i => !ways.ContainsKey(i) &&
                                                  !missingWayIds.Contains(i)).ToList();

            var needRelIds = relRelIds.Distinct()
                                      .Where(i => !relations.ContainsKey(i) &&
                                                  !missingRelationIds.Contains(i)).ToList();

            return needNodeIds.Count > 0 || needWayIds.Count > 0 || needRelIds.Count > 0
                ? new GeoRequest(needNodeIds, needWayIds, needRelIds)
                : null;
        });
    }

    private CompleteGeoObjects CompleteObjects(GeoContext context)
    {
        return _logger.Timed(LogLevel.Information, "Build complete objects", () =>
        {
            var allNodes = context.Nodes;
            var allWays = context.Ways;
            var allRelations = context.Relations;

            foreach (var way in allWays.Values)
            {
                var nodeIds = way.MissingNodeIds;
                var wayNodes = new NodeObject[nodeIds.Count];
                var count = 0;

                foreach (var nodeId in nodeIds)
                    if (allNodes.TryGetValue(nodeId, out var node))
                        wayNodes[count++] = node;

                if (count < wayNodes.Length)
                    Array.Resize(ref wayNodes, count);

                way.FillNodes(wayNodes);
            }

            foreach (var relation in allRelations.Values)
            {
                var members = new List<RelationMemberObject>(relation.MissingMembers.Count);

                foreach (var memberRef in relation.MissingMembers)
                    switch (memberRef.Type)
                    {
                        case OsmGeoType.Node:

                            if (allNodes.TryGetValue(memberRef.Id, out var node))
                                members.Add(new RelationMemberObject(node, memberRef.Role));

                            break;

                        case OsmGeoType.Way:

                            if (allWays.TryGetValue(memberRef.Id, out var way))
                                members.Add(new RelationMemberObject(way, memberRef.Role));

                            break;

                        case OsmGeoType.Relation:

                            if (allRelations.TryGetValue(memberRef.Id, out var childRelation))
                                members.Add(new RelationMemberObject(childRelation, memberRef.Role));

                            break;

                        default:
                            throw new InvalidOperationException();
                    }

                relation.FillMembers(members);
            }

            var waysNodeIds = allWays.Values.SelectMany(i => i.Nodes).Select(i => i.Id);
            var relationsNodeIds = allRelations.Values.SelectMany(i => i.Members.Nodes()).Select(i => i.Id);
            var childNodeIds = new HashSet<long>(waysNodeIds.Concat(relationsNodeIds));
            var childWayIds = new HashSet<long>(allRelations.Values.SelectMany(i => i.Members.Ways()).Select(i => i.Id));
            var childRelationIds = new HashSet<long>(allRelations.Values.SelectMany(i => i.Members.Relations()).Select(i => i.Id));

            var rootNodes = allNodes.Values.Where(i => !childNodeIds.Contains(i.Id)).ToList();
            var rootWays = allWays.Values.Where(i => !childWayIds.Contains(i.Id)).ToList();
            var rootRelations = allRelations.Values.Where(i => !childRelationIds.Contains(i.Id)).ToList();
            AddCycleRoots(rootRelations, allRelations.Values);

            var completeGeos = new CompleteGeoObjects
            (
                rootNodes,
                rootWays,
                rootRelations,
                missingNodeIds: context.MissingNodeIds,
                missingWayIds: context.MissingWayIds,
                missingRelationIds: context.MissingRelationIds
            );

            return completeGeos;
        });
    }

    // Every relation in a cycle is a child, so a cycle without outer parents needs one of its relations as a root.
    // Requested relations go first in the collection, so they are preferred.
    private static void AddCycleRoots(List<RelationObject> rootRelations, IEnumerable<RelationObject> allRelations)
    {
        var reached = new HashSet<RelationObject>(rootRelations.SelfAndDescendants());
        var cycleRoots = new List<RelationObject>();

        foreach (var relation in allRelations)
        {
            if (reached.Contains(relation))
                continue;

            var tree = new HashSet<RelationObject>(relation.SelfAndDescendants());
            cycleRoots.RemoveAll(tree.Contains);
            cycleRoots.Add(relation);
            reached.UnionWith(tree);
        }

        rootRelations.AddRange(cycleRoots);
    }

    #endregion

    private static string? CacheStepName(string? cacheName, int step) =>
        cacheName != null ? $"{cacheName} - step {step}" : null;
}
