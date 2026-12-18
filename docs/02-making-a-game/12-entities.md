# Entities

`Entities` keeps a game's things, such as animals, sparks or units: each is an `Entity` with components, structs of data. Entities with the same components are kept together, in a table with a column for each component, so code that goes through them reads memory in order, and [jobs](11-jobs.md) can split them among the CPU's cores.

## Components

A component is an unmanaged struct. Register each one once, and keep what `RegisterComponent` returns, an `EntityComponent<T>`, to name it:

```csharp
internal struct PlanetPlace
{
    public int Cell;
    public Vector3 Direction;
}

internal struct PlanetGrazer
{
    public int Carbon;
    public int Days;
}
```

```csharp
var place = Entities.RegisterComponent<PlanetPlace>();
var grazer = Entities.RegisterComponent<PlanetGrazer>();
```

There can be at most `Entities.MaximumComponentCount`, 64. Each registration is a new component, so two games, or two planets in one game, that register the same struct don't share each other's entities.

## Making and changing entities

```csharp
var placeOfGrazer = new PlanetPlace
{
    Cell = cell,
    Direction = direction
};
var newGrazer = new PlanetGrazer { Carbon = 1_000_000 };
var entity = Entities.Create(place, placeOfGrazer, grazer, newGrazer);

Entities.Get(entity, grazer).Carbon -= eaten;
Entities.Set(entity, sleeping, new Sleeping { Days = 3 });
Entities.Remove(entity, sleeping);
Entities.Destroy(entity);
```

- **`Create`** makes an entity with no components, one or two. `Set` adds more.
- **`Get`** gives a `ref` to the entity's component, to read or change in place. Asking for a component that the entity doesn't have is a [failed check](07-logging.md#checks). `Has` tells whether it has it.
- **`Set`** sets a component, and adds it if the entity doesn't have it yet. **`Remove`** takes one away. Both move the entity to the table of its new components.
- **`Destroy`** removes the entity. The last entity of its table takes its place, so a table has no gaps.
- **`IsAlive`** tells whether an entity is still there. An `Entity` that was destroyed stays destroyed: a new entity in its place is a different `Entity`, so an old one never finds it. `default(Entity)` is none, and `IsNone` says so.

`Get` and the spans below point into a table, so use them before making, destroying, or adding or removing components, which can move the table.

## Queries

A query names the components that entities must have. `GetChunks` goes through every table that has them, each a chunk with a span for each component and the entities themselves:

```csharp
var query = Entities.Query(place).With(grazer);
foreach (var chunk in Entities.GetChunks(query))
{
    foreach (ref readonly var placeOfGrazer in chunk.GetSpan(place))
    {
        counts[placeOfGrazer.Cell]++;
    }
}
```

`Entities.CountOf(query)` counts them. Don't make or destroy entities, or add or remove components, while going through a query's chunks: note what to change, and change it after, as the Planet game does with the grazers that die and have young.

## Jobs on entities

An `IEntityJob` runs on part of a chunk, the rows from `start` up to `end`. `Entities.Schedule` splits each table into batches and gives them to the [workers](11-jobs.md):

```csharp
internal readonly struct GrazingStep : IEntityJob
{
    public EntityComponent<PlanetPlace> Place { get; init; }

    public EntityComponent<PlanetGrazer> Grazer { get; init; }

    public ArrayFixed<int> FoodOfEach { get; init; }

    public void Execute(
        in EntityChunk chunk,
        int start,
        int end)
    {
        ReadOnlySpan<PlanetPlace> places = chunk.GetSpan(Place);
        var grazers = chunk.GetSpan(Grazer);
        ReadOnlySpan<int> foodOfEach = FoodOfEach.AsSpan();
        for (var row = start; row < end; row++)
        {
            grazers[row].Carbon += foodOfEach[places[row].Cell];
        }
    }
}
```

```csharp
var grazingStep = new GrazingStep
{
    Place = place,
    Grazer = grazer,
    FoodOfEach = foodOfEach
};
Entities.Schedule(grazingStep, query, batchSize: 256, after: plantsJob).Wait();
```

The job is a [job](11-jobs.md#what-a-job-holds) like any other: unmanaged, copied when it's scheduled, and each row written only by its own batch. `Schedule` returns a `Job` that's done when every table's batches are, and `after:` when no entity has the components. While it runs, making or destroying entities, or adding or removing components, is a failed check: wait for it first.

## Memory

`Game.Run` initializes the entities after the jobs, and shuts them down before them. Their memory comes from the memory's entities budget, `MemoryOptions.EntitiesBudget`, and grows as tables do. Making, changing and destroying entities, queries and jobs make no garbage. A test that doesn't run a game initializes them itself, after the memory, with `Entities.Initialize()`.
