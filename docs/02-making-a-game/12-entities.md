# Entities

DNA's entity component system (ECS) is a way to make a game out of many things that have data, and code that runs on all the things with the same data.

- **An entity** is one thing in the game, such as an animal, a spark or a unit. It's only an id, an `Entity`: its data is in its components.
- **A component** is a piece of data that an entity can have, such as where it is or how much it has eaten: a struct with fields and no code. An entity has any number of components, and can be given more or have some taken away while the game runs. What an entity is comes from the components it has, not from a type: a grazer is an entity with a place and a body.
- **A system** is the code that runs on every entity with a certain set of components, such as "every entity with a place and a body eats". In DNA, a [system](#systems) is a struct that a world keeps and runs, each time the game asks, in the order of its phase, with loops over [queries](#queries) or [jobs](#jobs-on-entities) on them.

Keeping the data apart from the code that uses it lets a game add a kind of thing by giving entities other components, instead of writing a new type for it, and lets the code that runs on many things read their data quickly.

Entities with the same set of components are kept together, in a table with a column for each component and a row for each entity, as in a spreadsheet. A system that goes through a table reads each column from start to end, which is the fastest way for the CPU to read memory, and [jobs](11-jobs.md) can split the rows among the CPU's cores. Giving an entity a component or taking one away moves it to the table of its new set of components, so it costs more than changing a component's values.

DNA's ECS follows the API of [Flecs](https://www.flecs.dev/flecs/), where it suits C# without delegates, strings or garbage.

## Worlds

A `World` holds entities, their tables, and the queries and [singletons](#singletons) that use them. A game makes the worlds it needs, each with a name, and destroys each when it's done with it:

```csharp
var world = World.Create("Planet"u8);

world.Destroy();
```

planetOS makes a world for each planet, and destroying the planet destroys its world. Worlds don't share entities, so two planets have their own grazers. Destroying a world destroys its entities with it, and an `Entity` of a world that was destroyed can't be used any more.

A `World` is a handle, so copying it gives the same world. `IsAlive` tells whether it's made and not destroyed yet, and using a world that isn't is a [failed check](07-logging.md#checks).

## Components

A component is an unmanaged struct, and its type names it. There's nothing to register:

```csharp
internal struct Place
{
    public int Cell;
    public Vector3 Direction;
}

internal struct Grazer
{
    public int Carbon;
    public int Days;
}
```

DNA Framework's source generator finds the structs that a game uses as components, [tags](#tags), [relationships](#relationships) and [systems](#systems), from the calls that use them, such as `Set`, `Add` and `AddSystem`. Before the game starts, it gives each a number, in the order of their names, so that the numbers are the same each time the game runs, and every world uses the same ones. A struct that the generator doesn't see, such as one used only through a type parameter, gets its number the first time it's used. The generator also writes down each struct's name and how to write its fields as text, for the [in-game editor](#inspecting). There can be at most `World.MaximumComponentCount`, 256, kinds of components, tags and relationships in a game.

## Making and changing entities

```csharp
var placeOfGrazer = new Place
{
    Cell = cell,
    Direction = direction
};
var newGrazer = new Grazer { Carbon = 1_000_000 };
var entity = world.CreateEntity().Set(placeOfGrazer).Set(newGrazer);

entity.Get<Grazer>().Carbon -= eaten;
entity.Set(new Sleeping { Days = 3 });
entity.Remove<Sleeping>();
entity.Destroy();
```

- **`CreateEntity`** makes an entity with no components.
- **`Set`** sets a component, and adds it if the entity doesn't have it yet. **`Remove`** takes one away. Both move the entity to the table of its new components, and both return the entity, so calls can follow one another.
- **`Get`** gives a `ref` to the entity's component, to read or change in place. Asking for a component that the entity doesn't have is a failed check. `Has` tells whether it has it.
- **`Destroy`** removes the entity. The last entity of its table takes its place, so a table has no gaps.
- **`IsAlive`** tells whether an entity is still there. An `Entity` that was destroyed stays destroyed: a new entity in its place is a different `Entity`, so an old one never finds it. `default(Entity)` is none, and `IsNone` says so.
- **`Slot`** is the entity's number in its world, from 1, which no other entity that's alive has. A new entity can get the slot of one that was destroyed, so it tells apart only entities that are alive, such as in a key to [sort](05-collections.md#sorting) them by.

An `Entity` knows its world, so it's used on its own, and an entity of one world is never one of another's.

`Get` and the spans below point into a table, so use them before making, destroying, or adding or removing components, which can move the table.

## Tags

A tag is a component with no data: an entity has it or doesn't. It sorts entities, such as the grazers that are hungry, without a field that every one of them carries and every loop has to check. A tag is a struct with nothing in it, which an entity is given with `Add`, not `Set`:

```csharp
internal readonly struct Hungry;
```

```csharp
entity.Add<Hungry>();
entity.Has<Hungry>();
entity.Remove<Hungry>();
```

`Add` and `Remove` move the entity to another table, as `Set` and `Remove` do for components. A table has no column for a tag, so a tag takes no memory for each entity. A struct is a tag or a component, not both. Setting a tag, or adding a component without a value, is a build error, [`DnaEntities0001`](../03-working-on-dna/03-compiler-rules.md#entity-rules), and a tag with fields is one too, `DnaEntities0002`. Where the generator can't see the struct, such as through a type parameter, it's a failed check when the game runs.

## Relationships

A relationship ties an entity to another, its target, such as a grazer to its herd. It's an empty struct, like a tag, that's added with a target. DNA has `ChildOf`, and a game can make its own:

```csharp
var herd = world.CreateEntity().Set(new Herd { Middle = cell });
var grazer = world.CreateEntity().Set(place).Set(body).Add<ChildOf>(herd);

var itsHerd = grazer.GetTarget<ChildOf>();
```

- **`entity.Add<R>(target)`** adds the relationship, or gives it another target if the entity has it already: an entity has one target for each relationship. A target that was destroyed, is of another world, or is the entity itself, is a failed check.
- **`entity.GetTarget<R>()`** gives the target, or no entity if it hasn't the relationship. `Has<R>()` and `Remove<R>()` work as they do for tags, and so do `With<R>()` and `Without<R>()` in queries.
- **`table.GetTargets<R>()`** gives the target of each row, in a loop over a query or in a [job](#jobs-on-entities):

```csharp
foreach (var table in grazers.With<ChildOf>())
{
    foreach (var herd in table.GetTargets<ChildOf>())
    {
        herd.Get<Herd>().Count++;
    }
}
```

- **`Get` finds its entity's table and row on each call.** On an Apple M4, with Zero C#, that takes about 10 nanoseconds, which is what finding the target in a `HashMapDynamic<Entity, Herd>` takes, and `Has` takes about 5.
- **Destroying a target** destroys the entities that are its `ChildOf`, and theirs, and takes other relationships to it away from the entities that have them.

As with tags, a struct that's a relationship can't be a component or a tag too, and it has no fields.

The target is kept in a column, as a component's value is, so the children of every herd are in the same table, rather than a table for each herd as in Flecs. A query can't ask for the children of one target: go through the targets instead. The world counts how many entities have each entity as a target, so destroying an entity that's no one's target costs no more than before.

## Queries

A query names the components and tags that entities must have, and those they mustn't:

```csharp
var grazers = world.Query<Place, Grazer>();
var hungryGrazers = grazers.With<Hungry>();
var fedGrazers = grazers.Without<Hungry>();
```

`Query` takes up to three types, and `With` and `Without` add more. A world keeps each query that it's asked for, with the tables that it matches, and adds each new table that does, so going through a query doesn't search for them. Asking for the same query again gives the one the world kept, so it costs a search of the world's queries, and nothing more: keep a query that's used often, as planetOS's grazers do. `With` and `Without` give another query, and don't change the one they're asked on. `world.Query()` finds every entity.

A `foreach` over a query goes through its tables that have entities. An `EntityTable` has a span for each of its components, and one of its entities, all in the same order:

```csharp
foreach (var table in grazers)
{
    foreach (ref readonly var placeOfGrazer in table.GetSpan<Place>())
    {
        counts[placeOfGrazer.Cell]++;
    }
}
```

`Count` counts the entities a query finds. Don't make or destroy entities, or add or remove components, while going through a query's tables: note what to change, and change it after, as planetOS does with the grazers that die and have young.

## Singletons

A singleton is data that a world has once, such as planetOS's cells, which every grazer reads, instead of a component of each entity. It's a value of a component that the world keeps apart from its entities, so no query finds it, and entities can still have the same component:

```csharp
var cells = Cells.Create(seed);
world.Set(cells);

ref readonly var found = ref world.Get<Cells>();
```

- **`world.Set`** sets the world's value of the component, and makes it if the world doesn't have one yet.
- **`world.Get`** gives a `ref` to it, to read or change in place. Asking for one that wasn't set is a failed check. `world.Has` tells whether it was.
- **`world.Remove`** takes it away.
- **What a singleton made is the game's to destroy,** before it destroys the world: the world frees the singleton's value, not the arrays that the value has, such as the cells' heights.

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
        ReadOnlySpan<Place> places = table.GetSpan<Place>();
        var grazers = table.GetSpan<Grazer>();
        ReadOnlySpan<float> heights = table.GetSingleton<Cells>().Heights.AsSpan();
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

The job is a [job](11-jobs.md#what-a-job-holds) like any other: unmanaged, copied when it's scheduled, and each row written only by its own batch. `Schedule` returns a `Job` that's done when every table's batches are, and `after:` when no entity has the components. While it runs, making or destroying entities, adding or removing components, or setting or removing a singleton, is a failed check: wait for it first. A job that a [system](#systems) schedules can change the entities it runs on, as below.

## Systems

An `ISystem` is a struct with the queries and memory it needs, which a world keeps and runs. planetOS counts its grazers with one:

```csharp
internal readonly struct Counting : ISystem
{
    private readonly EntityQuery _grazers;
    private readonly EntityQuery _hungryGrazers;

    public Counting(World world)
    {
        _grazers = world.Query<Place, Grazer>();
        _hungryGrazers = _grazers.With<Hungry>();
    }

    public void Run(World world)
    {
        ref var totals = ref world.Get<GrazerTotals>();
        totals.Count = 0;
        totals.Carbon = 0;
        foreach (var table in _grazers)
        {
            foreach (ref readonly var grazer in table.GetSpan<Grazer>())
            {
                totals.Count++;
                totals.Carbon += grazer.Carbon;
            }
        }

        totals.HungryCount = _hungryGrazers.Count;
    }

    public void Destroy()
    {
    }
}
```

```csharp
world.AddSystem(new Eating(world), SystemPhase.OnUpdate);
world.AddSystem(new Fates(world), SystemPhase.PostUpdate);
world.AddSystem(new Counting(world), SystemPhase.OnStore);

world.Progress();
```

- **`world.AddSystem`** copies the system into the world, in a phase: `OnLoad`, `PostLoad`, `PreUpdate`, `OnUpdate`, the default, `OnValidate`, `PostUpdate`, `PreStore` and `OnStore`, as in Flecs. Adding one while the world's systems run is a failed check.
- **`world.Progress`** runs the systems once, in the order of their phases, and those in the same phase in the order they were added. The game calls it when it wants them to run, such as once a frame, or, in planetOS, once a day.
- **The system's fields** stay between runs, as it's the world's copy that runs. Its `Destroy` frees what it made, and the world calls it when it's destroyed.
- **While the [profiler](15-profiler.md) records,** `Progress` times the world, each phase and each system, as blocks with their names.
- **The game's input to its systems,** such as the time or the day, goes in [singletons](#singletons), which the game sets before it calls `Progress`, and their output too, which the game reads after it.

While a system runs, destroying an entity, adding or removing a component or a tag, and setting a component that an entity doesn't have yet, which would move the entity to another table, wait until the system ends, so the system's queries go through the same tables from start to end. The world then makes them in the order they were asked for. Setting a component that the entity already has, and making an entity, are done at once. A system that adds a grazer's young makes the entity and sets its components, and finds it in its queries from the next system on.

A [job on entities](#jobs-on-entities) that a system schedules can change entities too: destroy them, add or remove components and tags, and set components, by the same rules. Each batch keeps its own changes, and the world makes them after the system ends, after the system's own, in the order of the job's tables and rows, whichever worker ran each batch, so a game does the same each time it's played. planetOS's grazers die, and grow hungry or fed, in the job that feeds them:

```csharp
if (grazer.Fate == Fate.Dies)
{
    entity.Destroy();
    continue;
}
```

A job can't make entities, as an entity's id would depend on which worker made it first. A system must wait for its jobs before it ends, and a job that no system scheduled can't change entities: both are failed checks.

## Inspecting

The [in-game editor](13-in-game-editor.md)'s Entities section shows what's in each world that's alive while the game runs: its systems, by phase, its singletons, its tables, with how many entities each has, empty ones too, except the table of entities with no components while it has none, and its entities, four at a time, with each component's fields and each relationship's target. A game shows it with `InGameEditor.ShowEntities()`, and doesn't need to pass it its worlds: a world joins the list when it's made and leaves when it's destroyed.

The names and fields come from the source generator: the fields and properties that the game's code can read, not private ones, written as numbers, `True` or `False`, vectors, entities by their number, such as `#12`, and enums by their names. A field of another type, such as an `ArrayFixed<float>`, shows its type. A struct that the generator didn't see shows its number and no fields.

The editor reads a world with functions that a game can call too:

- `WorldList.Read` gives the worlds that are alive, and `WorldList.Count` how many there are.
- A world has `SystemCount`, with `GetSystemName`, `GetSystemPhase` and `DescribeSystem` for each system, and `TableCount`, with `GetTable` for each table.
- A component is asked for by its number, from 0 up to `EntityComponents.Count`. `World.GetComponentName` gives its name, `EntityComponents.IsTag` and `IsRelationship` say what kind it is, and a number that isn't a component's has no name and is neither.
- A world has `HasSingleton` and `DescribeSingleton`, and a table has `HasComponent`, `DescribeComponent` for a row's fields, and `GetTarget` for a row's relationship.
- The `Describe` functions write into an `EntityFields`, which is made from a `StringFixed`, and `EntityFields.Write` writes an entity as its number.

## Memory

Each world has its own allocator, named after the world, so the memory's diagnostics show what each world uses. All worlds share the memory's entities budget, `MemoryOptions.EntitiesBudget`. A world's memory grows as its tables do, and destroying the world gives all of it back. Making, changing and destroying entities, queries, jobs and systems make no garbage. Make worlds after the memory is initialized, and schedule jobs on entities after the [jobs](11-jobs.md) are: `Game.Run` initializes both before it calls the game's `Run`, and a test that doesn't run a game initializes them itself.
