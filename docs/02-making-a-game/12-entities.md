# Entities

DNA's entity component system (ECS) is a way to make a game out of many things that have data, and code that runs on all the things with the same data.

- **An entity** is one thing in the game, such as an animal, a spark or a unit. It's only an id, an `Entity`: its data is in its components.
- **A component** is a piece of data that an entity can have, such as where it is or how much it has eaten: a struct with fields and no code. An entity has any number of components, and can be given more or have some taken away while the game runs. What an entity is comes from the components it has, not from a type: a grazer is an entity with a place and a body.
- **A system** is the code that runs on every entity with a certain set of components, such as "every entity with a place and a body eats". In DNA, a system is a loop over a [query](#queries), or a [job](#jobs-on-entities) on one, and the game calls it in the order it wants.

Keeping the data apart from the code that uses it lets a game add a kind of thing by giving entities other components, instead of writing a new type for it, and lets the code that runs on many things read their data quickly.

Entities with the same set of components are kept together, in a table with a column for each component and a row for each entity, as in a spreadsheet. A system that goes through a table reads each column from start to end, which is the fastest way for the CPU to read memory, and [jobs](11-jobs.md) can split the rows among the CPU's cores. Giving an entity a component or taking one away moves it to the table of its new set of components, so it costs more than changing a component's values.

DNA's ECS follows the API of [Flecs](https://www.flecs.dev/flecs/), where it suits C# without delegates, strings or garbage.

## Worlds

A `World` holds entities, their tables, and the queries and [singletons](#singletons) that use them. A game makes the worlds it needs, each with a name, and destroys each when it's done with it:

```csharp
var world = World.Create("Planet"u8);

world.Destroy();
```

The Planet game makes a world for each planet, and destroying the planet destroys its world. Worlds don't share entities, so two planets have their own grazers. Destroying a world destroys its entities with it, and an `Entity` of a world that was destroyed can't be used any more.

A `World` is a handle, so copying it gives the same world. `IsAlive` tells whether it's made and not destroyed yet, and using a world that isn't is a [failed check](07-logging.md#checks).

## Components

A component is an unmanaged struct, and its type names it. There's nothing to register:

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

The first time a struct is used as a component or a [tag](#tags), in any world, DNA gives it a number, and every world uses the same one. There can be at most `World.MaximumComponentCount`, 256, kinds of components and tags in a game.

## Making and changing entities

```csharp
var placeOfGrazer = new PlanetPlace
{
    Cell = cell,
    Direction = direction
};
var newGrazer = new PlanetGrazer { Carbon = 1_000_000 };
var entity = world.CreateEntity().Set(placeOfGrazer).Set(newGrazer);

entity.Get<PlanetGrazer>().Carbon -= eaten;
entity.Set(new Sleeping { Days = 3 });
entity.Remove<Sleeping>();
entity.Destroy();
```

- **`CreateEntity`** makes an entity with no components.
- **`Set`** sets a component, and adds it if the entity doesn't have it yet. **`Remove`** takes one away. Both move the entity to the table of its new components, and both return the entity, so calls can follow one another.
- **`Get`** gives a `ref` to the entity's component, to read or change in place. Asking for a component that the entity doesn't have is a failed check. `Has` tells whether it has it.
- **`Destroy`** removes the entity. The last entity of its table takes its place, so a table has no gaps.
- **`IsAlive`** tells whether an entity is still there. An `Entity` that was destroyed stays destroyed: a new entity in its place is a different `Entity`, so an old one never finds it. `default(Entity)` is none, and `IsNone` says so.

An `Entity` knows its world, so it's used on its own, and an entity of one world is never one of another's.

`Get` and the spans below point into a table, so use them before making, destroying, or adding or removing components, which can move the table.

## Tags

A tag is a component with no data: an entity has it or doesn't. It sorts entities, such as the grazers that are hungry, without a field that every one of them carries and every loop has to check. A tag is a struct with nothing in it, which an entity is given with `Add`, not `Set`:

```csharp
internal readonly struct PlanetHungry;
```

```csharp
entity.Add<PlanetHungry>();
entity.Has<PlanetHungry>();
entity.Remove<PlanetHungry>();
```

`Add` and `Remove` move the entity to another table, as `Set` and `Remove` do for components. A table has no column for a tag, so a tag takes no memory for each entity. A struct is a tag or a component, from the first time it's used: setting a tag, or adding a component without a value, is a failed check.

## Queries

A query names the components and tags that entities must have, and those they mustn't:

```csharp
var grazers = world.Query<PlanetPlace, PlanetGrazer>();
var hungryGrazers = grazers.With<PlanetHungry>();
var fedGrazers = grazers.Without<PlanetHungry>();
```

`Query` takes up to three types, and `With` and `Without` add more. A world keeps each query that it's asked for, with the tables that it matches, and adds each new table that does, so going through a query doesn't search for them. Asking for the same query again gives the one the world kept, so it costs a search of the world's queries, and nothing more: keep a query that's used often, as the Planet's grazers do. `With` and `Without` give another query, and don't change the one they're asked on. `world.Query()` finds every entity.

A `foreach` over a query goes through its tables that have entities. An `EntityTable` has a span for each of its components, and one of its entities, all in the same order:

```csharp
foreach (var table in grazers)
{
    foreach (ref readonly var placeOfGrazer in table.GetSpan<PlanetPlace>())
    {
        counts[placeOfGrazer.Cell]++;
    }
}
```

`Count` counts the entities a query finds. Don't make or destroy entities, or add or remove components, while going through a query's tables: note what to change, and change it after, as the Planet game does with the grazers that die and have young.

## Singletons

A singleton is data that a world has once, such as the Planet's cells, which every grazer reads, instead of a component of each entity. It's a value of a component that the world keeps apart from its entities, so no query finds it, and entities can still have the same component:

```csharp
var surface = new PlanetSurface
{
    Heights = heights,
    Neighbors = cells.Neighbors
};
world.Set(surface);

ref readonly var found = ref world.Get<PlanetSurface>();
```

- **`world.Set`** sets the world's value of the component, and makes it if the world doesn't have one yet.
- **`world.Get`** gives a `ref` to it, to read or change in place. Asking for one that wasn't set is a failed check. `world.Has` tells whether it was.
- **`world.Remove`** takes it away.

A system reads the singletons it needs from its world, rather than the game passing them to it each time. A [job on entities](#jobs-on-entities) reads one with `table.GetSingleton`, which gives a `ref readonly`, as every batch reads it at once.

## Jobs on entities

An `IEntityJob` runs on part of a table, the rows from `start` up to `end`. `world.Schedule` splits each table into batches and gives them to the [workers](11-jobs.md):

```csharp
internal readonly struct GrazingStep : IEntityJob
{
    public ArrayFixed<int> FoodOfEach { get; init; }

    public void Execute(
        in EntityTable table,
        int start,
        int end)
    {
        ReadOnlySpan<PlanetPlace> places = table.GetSpan<PlanetPlace>();
        var grazers = table.GetSpan<PlanetGrazer>();
        ReadOnlySpan<float> heights = table.GetSingleton<PlanetSurface>().Heights.AsSpan();
        ReadOnlySpan<int> foodOfEach = FoodOfEach.AsSpan();
        for (var row = start; row < end; row++)
        {
            var cell = places[row].Cell;
            if (heights[cell] > 0)
            {
                grazers[row].Carbon += foodOfEach[cell];
            }
        }
    }
}
```

```csharp
var grazingStep = new GrazingStep { FoodOfEach = foodOfEach };
world.Schedule(grazingStep, grazers, batchSize: 256, after: plantsJob).Wait();
```

The job is a [job](11-jobs.md#what-a-job-holds) like any other: unmanaged, copied when it's scheduled, and each row written only by its own batch. `Schedule` returns a `Job` that's done when every table's batches are, and `after:` when no entity has the components. While it runs, making or destroying entities, adding or removing components, or setting or removing a singleton, is a failed check: wait for it first.

## Memory

Each world has its own allocator, named after the world, so the memory's diagnostics show what each world uses. All worlds share the memory's entities budget, `MemoryOptions.EntitiesBudget`. A world's memory grows as its tables do, and destroying the world gives all of it back. Making, changing and destroying entities, queries and jobs make no garbage. Make worlds after the memory is initialized, and schedule jobs on entities after the [jobs](11-jobs.md) are: `Game.Run` initializes both before it calls the game's `Run`, and a test that doesn't run a game initializes them itself.
