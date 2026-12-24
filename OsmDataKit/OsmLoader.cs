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

public sealed class OsmLoader
{
    private const string _defaultCacheDirectory = "$osm-cache";

    private readonly ILogger _logger;
    private readonly CacheProvider _cache;

    public string CacheDirectory { get; }

    public OsmLoader(string? cacheDirectory = null, ILogger? logger = null)
    {
        CacheDirectory = cacheDirectory != null
            ? Guard.NotNullOrWhiteSpace(cacheDirectory, nameof(cacheDirectory))
            : _defaultCacheDirectory;

        _logger = logger ?? NullLogger.Instance;
        _cache = new CacheProvider(CacheDirectory, _logger);
    }

    #region Validate

    public void ValidateSource(string pbfPath)
    {
        Guard.NotNull(pbfPath, nameof(pbfPath));

        _logger.Timed(LogLevel.Information, $"Validate OSM source \"{pbfPath}\"", () =>
        {
            var previousType = OsmGeoType.Node;
            long? previousId = 0;
            long thisCount = 0;
            long totalCount = 0;
            var noIdCount = 0;
            var wayNoNodesCount = 0;
            var relNoMembersCount = 0;
            var relNoRoleCount = 0;

            using (var fileStream = File.OpenRead(pbfPath))
            {
                var osmSource = new PBFOsmStreamSource(fileStream);

                foreach (var osmGeo in osmSource)
                {
                    totalCount++;

                    if (osmGeo.Type > previousType)
                    {
                        _logger.LogInformation("{Count} {Type}s found", thisCount, previousType.ToString().ToLower());
                        thisCount = 0;
                        previousType = osmGeo.Type;
                        previousId = 0;
                    }

                    thisCount++;
                    var id = osmGeo.Id;

                    if (id != null)
                    {
                        if (osmGeo.Type < previousType || id < previousId)
                            _logger.LogWarning(
                                "Entries not sorted: was {PreviousType}-{PreviousId}, then {Type}-{Id}",
                                previousType, previousId, osmGeo.Type, id);

                        previousId = id;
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

            _logger.LogInformation("{Count} {Type}s found", thisCount, previousType.ToString().ToLower());
            _logger.LogInformation("{Count} total entries", totalCount);

            if (noIdCount > 0)
                _logger.LogWarning("{Count} entries has no id", noIdCount);

            if (wayNoNodesCount > 0)
                _logger.LogWarning("{Count} ways has no nodes", wayNoNodesCount);

            if (relNoMembersCount > 0)
                _logger.LogWarning("{Count} relation has no members", relNoMembersCount);

            if (relNoRoleCount > 0)
                _logger.LogWarning("{Count} relation members has no role", relNoRoleCount);
        });
    }

    #endregion

    #region Load objects

    public GeoObjects LoadObjects(string pbfPath, Func<OsmGeo, bool> filter)
    {
        Guard.NotNull(pbfPath, nameof(pbfPath));
        Guard.NotNull(filter, nameof(filter));

        return new(Load(pbfPath, cacheName: null, filter, loadAllRelations: false));
    }

    public GeoObjects LoadObjects(string pbfPath, string cacheName, Func<OsmGeo, bool> filter)
    {
        Guard.NotNull(pbfPath, nameof(pbfPath));
        Guard.NotNullOrWhiteSpace(cacheName, nameof(cacheName));
        Guard.NotNull(filter, nameof(filter));

        return new(Load(pbfPath, cacheName, filter, loadAllRelations: false));
    }

    private GeoContext Load(string pbfPath, string? cacheName, Func<OsmGeo, bool> filter, bool loadAllRelations) =>
        _logger.Timed(LogLevel.Information, $"Load geo objects \"{pbfPath}\"", () =>
        {
            var useCache = cacheName != null;

            if (useCache && _cache.Has(cacheName!))
                return _cache.Get(cacheName!);

            var loadedNodes = new Dictionary<long, NodeObject>();
            var loadedWays = new Dictionary<long, WayObject>();
            var loadedRelations = new Dictionary<long, RelationObject>();
            var allRelations = loadAllRelations ? new Dictionary<long, RelationObject>() : null;

            using (var fileStream = File.OpenRead(pbfPath))
            {
                var source = new PBFOsmStreamSource(fileStream);

                foreach (var osmGeo in source)
                    switch (osmGeo.Type)
                    {
                        case OsmGeoType.Node:

                            if (filter(osmGeo))
                                loadedNodes.Add(osmGeo.Id!.Value, new NodeObject((Node)osmGeo));

                            break;

                        case OsmGeoType.Way:

                            if (filter(osmGeo))
                                loadedWays.Add(osmGeo.Id!.Value, new WayObject((Way)osmGeo));

                            break;

                        case OsmGeoType.Relation:
                            RelationObject? relation = null;

                            if (loadAllRelations)
                                allRelations!.Add(osmGeo.Id!.Value, relation = new RelationObject((Relation)osmGeo));

                            if (filter(osmGeo))
                                loadedRelations.Add(osmGeo.Id!.Value, relation ?? new RelationObject((Relation)osmGeo));

                            break;

                        default:
                            throw new InvalidOperationException();
                    }
            }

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

    public GeoObjects LoadObjects(string pbfPath, GeoRequest request)
    {
        Guard.NotNull(pbfPath, nameof(pbfPath));
        Guard.NotNull(request, nameof(request));

        return new(Load(pbfPath, cacheName: null, request, loadAllRelations: false));
    }

    public GeoObjects LoadObjects(string pbfPath, string cacheName, GeoRequest request)
    {
        Guard.NotNull(pbfPath, nameof(pbfPath));
        Guard.NotNullOrWhiteSpace(cacheName, nameof(cacheName));
        Guard.NotNull(request, nameof(request));

        return new(Load(pbfPath, cacheName, request, loadAllRelations: false));
    }

    private GeoContext Load(string pbfPath, string? cacheName, GeoRequest request, bool loadAllRelations) =>
        _logger.Timed(LogLevel.Information, $"Load geo objects \"{pbfPath}\"", () =>
        {
            var useCache = cacheName != null;

            if (useCache && _cache.Has(cacheName!))
                return _cache.Get(cacheName!);

            var requestNodeIds = request.NodeIds != null
                ? new HashSet<long>(request.NodeIds)
                : new HashSet<long>();

            var requestWayIds = request.WayIds != null
                ? new HashSet<long>(request.WayIds)
                : new HashSet<long>();

            var requestRelationIds = request.RelationIds != null
                ? new HashSet<long>(request.RelationIds)
                : new HashSet<long>();

            var loadedNodes = new Dictionary<long, NodeObject>();
            var loadedWays = new Dictionary<long, WayObject>();
            var loadedRelations = new Dictionary<long, RelationObject>();
            var allRelations = loadAllRelations ? new Dictionary<long, RelationObject>() : null;
            List<long>? missingNodeIds = null;
            List<long>? missingWayIds = null;

            using (var fileStream = File.OpenRead(pbfPath))
            {
                var source = new PBFOsmStreamSource(fileStream);
                var thisType = requestNodeIds.Count > 0 ? OsmGeoType.Node : requestWayIds.Count > 0 ? OsmGeoType.Way : OsmGeoType.Relation;
                var relationsNeeded = requestRelationIds.Count > 0 || loadAllRelations;
                var waysNeeded = requestWayIds.Count > 0 || !relationsNeeded;
                long id;

                while (source.MoveNext(
                    ignoreNodes: thisType > OsmGeoType.Node,
                    ignoreWays: thisType > OsmGeoType.Way || !waysNeeded,
                    ignoreRelations: false))
                {
                    var osmGeo = source.Current();

                    switch (thisType)
                    {
                        case OsmGeoType.Node:

                            if (osmGeo.Type == OsmGeoType.Node)
                            {
                                id = osmGeo.Id!.Value;

                                if (requestNodeIds.Contains(id))
                                {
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
                                allRelations!.Add(id, relation = new RelationObject((Relation)osmGeo));

                            if (requestRelationIds.Contains(id))
                            {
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

    public CompleteGeoObjects LoadCompleteObjects(
        string pbfPath, GeoRequest request, int? stepLimit = null, bool lowMemoryMode = false)
    {
        Guard.NotNull(pbfPath, nameof(pbfPath));
        Guard.NotNull(request, nameof(request));
        Guard.Positive(stepLimit, nameof(stepLimit));

        return LoadComplete(pbfPath, cacheName: null, request, filter: null, stepLimit, loadAllRelations: !lowMemoryMode);
    }

    public CompleteGeoObjects LoadCompleteObjects(
        string pbfPath, string cacheName, GeoRequest request, int? stepLimit = null, bool lowMemoryMode = false)
    {
        Guard.NotNull(pbfPath, nameof(pbfPath));
        Guard.NotNullOrWhiteSpace(cacheName, nameof(cacheName));
        Guard.NotNull(request, nameof(request));
        Guard.Positive(stepLimit, nameof(stepLimit));

        return LoadComplete(pbfPath, cacheName, request, filter: null, stepLimit, loadAllRelations: !lowMemoryMode);
    }

    public CompleteGeoObjects LoadCompleteObjects(
        string pbfPath, Func<OsmGeo, bool> filter, int? stepLimit = null, bool lowMemoryMode = false)
    {
        Guard.NotNull(pbfPath, nameof(pbfPath));
        Guard.NotNull(filter, nameof(filter));
        Guard.Positive(stepLimit, nameof(stepLimit));

        return LoadComplete(pbfPath, cacheName: null, request: null, filter, stepLimit, loadAllRelations: !lowMemoryMode);
    }

    public CompleteGeoObjects LoadCompleteObjects(
        string pbfPath, string cacheName, Func<OsmGeo, bool> filter, int? stepLimit = null, bool lowMemoryMode = false)
    {
        Guard.NotNull(pbfPath, nameof(pbfPath));
        Guard.NotNullOrWhiteSpace(cacheName, nameof(cacheName));
        Guard.NotNull(filter, nameof(filter));
        Guard.Positive(stepLimit, nameof(stepLimit));

        return LoadComplete(pbfPath, cacheName, request: null, filter, stepLimit, loadAllRelations: !lowMemoryMode);
    }

    private CompleteGeoObjects LoadComplete(
        string pbfPath, string? cacheName, GeoRequest? request, Func<OsmGeo, bool>? filter, int? stepLimit, bool loadAllRelations) =>
        _logger.Timed(LogLevel.Information, "Load complete geo objects" + (loadAllRelations ? "" : " (Low memory mode)"), () =>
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
                    context = Load(pbfPath, cacheFirstStepName, request, loadAllRelations);
                else
                if (filter != null)
                    context = Load(pbfPath, cacheFirstStepName, filter, loadAllRelations);
                else
                    throw new InvalidOperationException();
            });

            if (context == null)
                throw new InvalidOperationException();

            var doneSteps = 1;

            if (stepLimit != 1)
                for (var step = 2; stepLimit == null || step <= stepLimit; step++)
                {
                    var needNextStep = LoadStep(pbfPath, cacheName, context, step);
                    doneSteps = step;

                    if (!needNextStep)
                        break;
                }

            _logger.Timed(LogLevel.Debug, "Sort missing ids", () =>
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
                _logger.LogInformation("Delete {Count} extra cache files", doneSteps);

                for (var i = 1; i <= doneSteps; i++)
                    _cache.Delete(CacheStepName(cacheName!, i)!);
            }

            return CompleteObjects(context);
        });

    private void FilterAllRelations(GeoContext context, Dictionary<long, RelationObject> allRelations) =>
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

    private bool LoadStep(string pbfPath, string? cacheName, GeoContext context, int step) =>
        _logger.Timed(LogLevel.Information, $"Step {step}", () =>
        {
            var useCache = cacheName != null;
            var cacheStepName = CacheStepName(cacheName, step);
            GeoContext newContext;

            if (useCache && _cache.Has(cacheStepName!))
                newContext = _cache.Get(cacheStepName!);
            else
            {
                List<long>? needNodeIds = null;
                List<long>? needWayIds = null;
                List<long>? needRelIds = null;

                _logger.Timed(LogLevel.Debug, "Calculate request", () =>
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

                    needNodeIds = wayNodeIds.Concat(relNodeIds).Distinct()
                                            .Where(i => !nodes.ContainsKey(i) &&
                                                        !missingNodeIds.Contains(i)).ToList();

                    needWayIds = relWayIds.Distinct()
                                          .Where(i => !ways.ContainsKey(i) &&
                                                      !missingWayIds.Contains(i)).ToList();

                    needRelIds = relRelIds.Distinct()
                                          .Where(i => !relations.ContainsKey(i) &&
                                                      !missingRelationIds.Contains(i)).ToList();
                });

                if (needNodeIds!.Count == 0 && needWayIds!.Count == 0 && needRelIds!.Count == 0)
                {
                    _logger.LogInformation("No load needed");
                    return false;
                }

                var newRequest = new GeoRequest(needNodeIds, needWayIds, needRelIds);
                newContext = Load(pbfPath, cacheStepName, newRequest, loadAllRelations: false);
            }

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

            return true;
        });

    private CompleteGeoObjects CompleteObjects(GeoContext context) =>
        _logger.Timed(LogLevel.Information, "Build complete objects", () =>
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

                foreach (var memberInfo in relation.MissingMembers)
                    switch (memberInfo.Type)
                    {
                        case OsmGeoType.Node:

                            if (allNodes.TryGetValue(memberInfo.Id, out var node))
                                members.Add(new RelationMemberObject(node, memberInfo.Role));

                            break;

                        case OsmGeoType.Way:

                            if (allWays.TryGetValue(memberInfo.Id, out var way))
                                members.Add(new RelationMemberObject(way, memberInfo.Role));

                            break;

                        case OsmGeoType.Relation:

                            if (allRelations.TryGetValue(memberInfo.Id, out var childRelation))
                                members.Add(new RelationMemberObject(childRelation, memberInfo.Role));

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
