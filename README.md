# [![OsmDataKit project](https://raw.githubusercontent.com/chubrik/OsmDataKit/main/icon.png)](#) OsmDataKit
[![NuGet package](https://img.shields.io/nuget/v/OsmDataKit)](https://www.nuget.org/packages/OsmDataKit/)
[![CI](https://github.com/chubrik/OsmDataKit/actions/workflows/ci.yml/badge.svg)](https://github.com/chubrik/OsmDataKit/actions/workflows/ci.yml)
[![MIT license](https://img.shields.io/github/license/chubrik/OsmDataKit)](https://github.com/chubrik/OsmDataKit/blob/main/LICENSE) 
[![Nuget downloads](https://img.shields.io/nuget/dt/OsmDataKit)](https://www.nuget.org/packages/OsmDataKit/)
[![GitHub stars](https://img.shields.io/github/stars/chubrik/OsmDataKit?style=social)](https://github.com/chubrik/OsmDataKit/stargazers)

The **OsmDataKit** is a tool for convenient work with the OpenStreetMap database,
built on top of [OsmSharp](https://github.com/OsmSharp/core).
Allows loading from a PBF file a set of elementary objects as well as nested tree structures.
It caches load results. Resistant to the integrity violations of the base.
Saves RAM, allows you to work with whole continents.
<br><br>

## Why not just OsmSharp?

1. **Complex and inconvenient requests.**
When using OsmSharp, you cannot just make a conceptual query and get what you need.
The filter is applied before complete objects are built and knows nothing about nesting,
so it must pass absolutely all elements that *potentially* may be part of complete objects.
Any mistake silently drops objects from the result.
    - **Solution.** When using OsmDataKit, you need to specify the minimum information in the request.
    All dependent elements upon loading will be automatically found and assembled into complete objects.

2. **Lack of RAM.** This follows from the previous problem. To build complete relations,
the filter has to pass all the ways of the file, and OsmSharp keeps the nodes of all these ways in RAM.
Even working with a small country, you can easily use up 16 GB of RAM.
But what if you need the whole world?
    - **Solution.** OsmDataKit reads the database in several passes (usually three)
    and loads only the members of the requested objects.
    It keeps only the necessary minimum of information, such as coordinates, tags and relationships between elements.

3. **Silent loss or crash on integrity violation.** There are inevitably some integrity violations in the OSM database.
For example, one Way may lose one Node. In this situation, OsmSharp silently drops the whole way,
as well as every relation that contains it, and you will not even know about it.
And two relations that refer to each other crash the process with a stack overflow.
    - **Solution.** If there is no element in the database, OsmDataKit will still construct a complete object,
    convenient for use in your project. Information on all missing elements will be available in the load results.
    Relations that refer to each other are loaded as well.

4. **Coordinates with binary tails.** OSM stores coordinates with a precision of 7 decimal places,
but OsmSharp returns about a third of them with a tail: `53.904539800000006` instead of `53.9045398`.
    - **Solution.** OsmDataKit returns exactly the values stored in OSM.
<br><br><br>

## Install
    dotnet add package OsmDataKit
<br>

## Usage
```csharp
using OsmDataKit;
using OsmSharp;

// Sample queries by filter and by IDs
bool requestByFilter(OsmGeo geo) => geo.Tags.ContainsKey("place");
var requestByIds = new GeoRequest(nodeIds, wayIds, relationIds);
var requestByRelationId = new GeoRequest(relationIds: [1124039]);

var loader = new OsmLoader();

// Loading elementary geo objects
GeoObjects geosByFilter = loader.LoadObjects(pathToPbf, requestByFilter);
GeoObjects geosByIds = loader.LoadObjects(pathToPbf, requestByIds);

// Loading complete geo objects
CompleteGeoObjects completeByFilter = loader.LoadCompleteObjects(pathToPbf, requestByFilter);
CompleteGeoObjects completeByIds = loader.LoadCompleteObjects(pathToPbf, requestByIds);
```
<br>

The result of loading elementary geo objects will be the class `GeoObjects`.
It contains flat lists of all the geo objects found by your request.
Also contains the IDs of objects not found in the database.
```csharp
class GeoObjects
{
  IReadOnlyList<NodeObject> Nodes
  IReadOnlyList<WayObject> Ways
  IReadOnlyList<RelationObject> Relations
  IReadOnlyList<long> MissingNodeIds
  IReadOnlyList<long> MissingWayIds
  IReadOnlyList<long> MissingRelationIds
}
```
Elementary objects are not linked to each other: `way.Nodes` and `relation.Members` are empty,
and the references to nested objects are in `way.MissingNodeIds` and `relation.MissingMembers`.
<br>

The result of loading complete geo objects will be the class `CompleteGeoObjects`.
It contains top-level geo objects, and all other elements are nested in a tree, according to their conceptual hierarchy.
Also contains the IDs of objects not found in the database.
```csharp
class CompleteGeoObjects
{
  IReadOnlyList<NodeObject> RootNodes
  IReadOnlyList<WayObject> RootWays
  IReadOnlyList<RelationObject> RootRelations
  IReadOnlyList<long> MissingNodeIds
  IReadOnlyList<long> MissingWayIds
  IReadOnlyList<long> MissingRelationIds
}
```
In complete objects, `way.MissingNodeIds` and `relation.MissingMembers` contain
only the references to objects not found in the database, and `IsFullyLoaded()` tells if there are none.

### Working with objects
```csharp
// All the objects of the tree, each of them once
IEnumerable<NodeObject> allNodes = completeByFilter.AllNodes();
IEnumerable<WayObject> allWays = completeByFilter.AllWays();
IEnumerable<RelationObject> allRelations = completeByFilter.AllRelations();

foreach (RelationObject relation in completeByFilter.RootRelations)
{
    string? name = relation.Tags.TryGetValue("name", out var value) ? value : null;
    string url = relation.Url; // https://www.openstreetmap.org/relation/1124039

    // Direct members by their type and role
    IEnumerable<WayObject> outerWays = relation.Members.Where(i => i.Role == "outer").Ways();

    // All the nested objects at any depth
    IEnumerable<NodeObject> nodes = relation.AllChildNodes();

    // The center of the bounding box
    Location center = relation.CenterLocation();
}
```

### Low memory mode
By default, OsmDataKit keeps all the relations of the database in memory during the first pass,
so that nested relations do not need extra passes. For a whole continent, this can take a lot of memory.
With `lowMemoryMode`, only the necessary relations are kept, at the cost of one more pass for each nesting level.
```csharp
var complete = loader.LoadCompleteObjects(pathToPbf, requestByFilter, lowMemoryMode: true);
```

### Caching
Loading from the database takes significant time, for continents it can be hours.
OsmDataKit allows you to cache the result of any request to a file. To do this, specify the argument `cacheName`.
```csharp
var loader = new OsmLoader(cacheDirectory: "osm-cache");

var geosByFilter = loader.LoadObjects(pathToPbf, cacheName: "geosByFilter", requestByFilter);
var geosByIds = loader.LoadObjects(pathToPbf, cacheName: "geosByIds", requestByIds);
var completeByFilter = loader.LoadCompleteObjects(pathToPbf, cacheName: "completeByFilter", requestByFilter);
var completeByIds = loader.LoadCompleteObjects(pathToPbf, cacheName: "completeByIds", requestByIds);
```

### Cancellation
Every loading method accepts a `CancellationToken`. A canceled load throws `OperationCanceledException`.
If the cache is used, the finished steps stay in it, so the next load continues from where it was stopped.
```csharp
using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancellation.Cancel(); };

var complete = loader.LoadCompleteObjects(
    pathToPbf, cacheName: "complete", requestByFilter, cancellationToken: cancellation.Token);
```

### Logging
By default, OsmDataKit writes nothing. To see the progress, pass any `ILogger` from `Microsoft.Extensions.Logging`.
The built-in `OsmConsoleLogger` writes nested steps with their duration to the console.
```csharp
using OsmDataKit.Logging;

var loader = new OsmLoader(logger: new OsmConsoleLogger());
```

### Repeated IDs
If an ID is repeated in the file, only the first entry is loaded, and the rest are skipped with a warning in the log.
So a history file (`.osh.pbf`) is loaded without a crash, but the result is the earliest version of each object,
including the objects deleted later.
<br><br><br>

## Projects
The OsmDataKit was designed for toponymic science projects —
[Toponim.by](https://github.com/chubrik/Toponym) and [Toponym.org](https://toponym.org/).
<br><br>

## License
The OsmDataKit is licensed under the [MIT license](https://github.com/chubrik/OsmDataKit/blob/main/LICENSE).
<br><br>
