# Entities

DNA's entity component system (ECS) makes a game out of many things that have data, and code that runs on all the things with the same data.

- **An entity** is one thing in the game, such as an animal. It's only a handle, an `Entity`: its data is in its components.
- **A component** is a piece of data that an entity can have, such as where it is: a struct with fields and no code. An entity can be given components, and have them taken away, while the game runs.
- **A system** is the code that runs on every entity with a certain set of components. In DNA, a [system](#systems) is a struct that a world runs, with loops over [queries](#queries), or a parallel system that runs on the rows of one.

Entities with the same set of components are kept together, in a table with a column for each component and a row for each entity. Giving an entity a component or taking one away moves it to another table, so it costs more than changing a component's values.

## Worlds

A `World` holds entities, and the queries and [singletons](#singletons) that use them. A game makes the worlds it needs, each with a name, and destroys each when it's done with it:

```csharp
var world = World.Create("Planet"u8);

world.Destroy();
```

Worlds don't share entities. Destroying a world destroys its entities with it.

Copying a `World` gives the same world. Using one that was destroyed is a [failed check](07-logging.md#checks).

All worlds share the memory's entities budget, `MemoryOptions.EntitiesBudget`. `App.Run` initializes the memory and the [workers](11-workers.md) that worlds use. A test that doesn't run a game initializes the memory itself, with `Memory.Initialize`, and can't run parallel systems.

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

A game has at most `World.MaximumComponentCount`, 256, kinds of components, tags and relationships.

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
- **`Set`** sets a component, and adds it if the entity doesn't have it yet. **`Remove`** takes one away. Both return the entity, so calls can follow one another.
- **`Get`** gives a `ref` to the entity's component, to read or change in place. Asking for a component that the entity doesn't have is a failed check. `Has` tells whether it has it.
- **`IsAlive`** tells whether an entity is still there. An `Entity` that was destroyed stays destroyed: a new entity in its place is a different `Entity`. `default(Entity)` is none, and `IsNone` says so.
- **`world.KeepEntities<T>()`** says that the game needs every entity with a `T`, such as planetOS's map cells. Destroying one is a failed check, and so is destroying its parent.
- **`Slot`** is the entity's number in its world, from 1. A new entity can get the slot of one that was destroyed, so it tells apart only entities that are alive, such as in a key to [sort](05-collections.md#sorting) them by.

`Get` and the spans below point into a table. Use them before making or destroying entities, or adding or removing components, which can move the table.

### Kinds

Each component that `Set` adds moves the entity to another table. An entity made with many components at once is made from a kind instead, which puts it straight in its table:

```csharp
var cellKind = default(EntityKind)
    .With<Ground>()
    .With<Moisture>()
    .With<Ice>();

var cell = world.CreateEntity(cellKind).Set(ground);
```

- **A kind is built once,** and its components start at zero in each entity made from it. `Set` then writes in place.
- **A kind has components only.** A tag or a relationship is added to the entity afterwards.

## Tags

A tag is a component with no data: an entity has it or doesn't. It sorts entities, such as the grazers that are hungry. A tag is a struct with nothing in it, which an entity is given with `Add`, not `Set`:

```csharp
internal readonly struct Hungry;
```

```csharp
entity.Add<Hungry>();
entity.Has<Hungry>();
entity.Remove<Hungry>();
```

`Add` and `Remove` move the entity to another table. A struct is a tag or a component, not both. Setting a tag, or adding a component without a value, is a build error, [`DnaEntities0001`](../03-working-on-dna/03-compiler-rules.md#entity-rules). A tag with fields is one too, `DnaEntities0002`.

## Relationships

A relationship ties an entity to another, its target, such as a grazer to its herd. It's an empty struct, like a tag, that's added with a target. DNA has `ChildOf`, and a game can make its own:

```csharp
var herd = world.CreateEntity().Set(new Herd { Middle = cell });
var grazer = world.CreateEntity().Set(place).Set(body).Add<ChildOf>(herd);

var itsHerd = grazer.GetTarget<ChildOf>();
```

- **`entity.Add<R>(target)`** adds the relationship, or gives it another target if the entity has it already: an entity has one target for each relationship. A target that was destroyed, is of another world, or is the entity itself, is a failed check.
- **`entity.GetTarget<R>()`** gives the target, or no entity if it hasn't the relationship. `Has<R>()` and `Remove<R>()` work as they do for tags, and so do `With<R>()` and `Without<R>()` in queries.
- **`table.GetTargets<R>()`** gives the target of each row, in a loop over a query, as here, and `batch.GetTargets<R>()` does in a [parallel system](#systems), which can only read the targets:

```csharp
foreach (var table in grazers.With<ChildOf>())
{
    foreach (var herd in table.GetTargets<ChildOf>())
    {
        herd.Get<Herd>().Count++;
    }
}
```

- **Destroying a target** destroys the entities that are its `ChildOf`, and theirs. It takes other relationships to it away from the entities that have them.
- **A query can't ask for the children of one target:** go through the targets instead.

A struct that's a relationship can't be a component or a tag too, and it has no fields.

## Queries

A query names the components and tags that entities must have, and those they mustn't:

```csharp
var grazers = world.Query<Place, Grazer>();
var hungryGrazers = grazers.With<Hungry>();
var fedGrazers = grazers.Without<Hungry>();
```

`Query` takes up to three types, and `With` and `Without` add more.

- **`With` and `Without` give another query,** and don't change the one they're asked on.
- **`world.Query()`** finds every entity.
- **Keep a query that's used often,** because asking for one searches the world's queries.
- **A world has at most `World.MaximumQueryCount`, 256, different queries.** Each type that's added makes one, so `Query<Place, Grazer>()` makes two. Making more is a failed check.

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

`table.Has<T>()` says whether a table's entities have a component or a tag that the query didn't ask for.

`Count` counts the entities a query finds. Don't make or destroy entities, or add or remove components, while going through a query's tables: note what to change, and change it after. A loop whose own table changed is a failed check. In a [system](#systems), most of these changes wait until it ends.

## Singletons

A singleton is data that a world has once, such as planetOS's climate, which every cell reads. No query finds it, and entities can still have the same component:

```csharp
world.Set(Climate.Create());

ref var climate = ref world.Get<Climate>();
```

- **`world.Set`, `Get`, `Has` and `Remove`** work on the world's value as an entity's do on its component. Asking for one that wasn't set is a failed check.
- **What a singleton made is the game's to destroy,** before it destroys the world. The world frees the singleton's value, not the arrays that the value has, such as the air's temperatures of each latitude.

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

- **`world.AddSystem`** copies the system into the world, in a phase: `OnLoad`, `PostLoad`, `PreUpdate`, `OnUpdate`, the default, `OnValidate`, `PostUpdate`, `PreStore` or `OnStore`. A world has at most `World.MaximumSystemCount`, 64. Adding more, or adding one while the world's systems run, is a failed check.
- **`world.Progress`** runs the systems once, in the order of their phases, and those in the same phase in the order they were added. The game calls it when it wants them to run, such as once a frame.
- **`world.Run`** runs a system once without adding it, such as to show a change while the game is paused. The world doesn't keep it or destroy it.
- **A system that runs less often** says in how many progresses it runs once, as it says its budget. planetOS's world progresses once a step, and its animals' systems run once a day, with `public static int ProgressesPerRun => Climate.StepsPerDay;`.
- **The system's fields** stay between runs. Its `Destroy` frees what it made, and the world calls it when it's destroyed.
- **The [profiler](15-profiler.md)** times the world, each phase and each system, as blocks with their names.
- **The game's input to its systems,** such as the time, goes in [singletons](#singletons), which the game sets before it calls `Progress`. Their output does too, which the game reads after it.

An `IParallelSystem` runs on the rows of a query, on all of the CPU's cores. planetOS's grazers eat and move with one:

```csharp
internal readonly struct GrazersStep : IParallelSystem
{
    public void Run(in EntityBatch batch)
    {
        var grazers = batch.Write<Grazer>();
        var places = batch.Read<Place>();
        ReadOnlySpan<Grazing> grazing = batch.GetSingleton<Cells>().Table.GetSpan<Grazing>();
        foreach (var row in batch)
        {
            grazers.Get(row).Carbon += grazing[places[row].Cell].FoodOfEach;
        }
    }
}
```

```csharp
world.AddSystem(default(GrazersStep), world.Query<Place, Grazer>().With<ChildOf>(), SystemPhase.OnUpdate);
```

- **The world splits each table of the query into batches of rows,** runs them on the [workers](11-workers.md), and waits for them before the next system. A system's `Run` gets one batch, and a `foreach` over it gives its rows.
- **Each row is written only by its own batch,** with `batch.Write`. It can read any row, with `batch.Read`, the singletons, with `batch.GetSingleton`, and the rows of other tables.
- **It has no memory of its own between runs,** and no `Destroy`. What it keeps goes in components and singletons.
- **Its changes to entities follow the rules below,** but it can't make entities, which is a failed check. The world makes them in the order of the tables and rows, however they were split, so a game does the same on every computer.

While a system runs:

- **Some changes wait until it ends:** destroying an entity, adding or removing a component or a tag, and setting a component that an entity doesn't have yet. The world then makes them in the order they were asked for. An entity whose new parent was destroyed in the same system is destroyed too.
- **Others are done at once:** making an entity, and setting a component that the entity already has. Setting a component after removing it keeps it.
- **An entity that a system makes** and sets components on is in the queries from the next system on.

### Changing one while the game runs

A game whose project file has `<IsEnabledGameLibrary>true</IsEnabledGameLibrary>`, as arenaOS's does, also builds its code as a library when it's built with Zero C#. The game then runs its systems, and DNA Engine's, from that library.

- **After a change to a system,** [build only the game's libraries](14-plugins.md#changing-one-while-the-game-runs). A game that's running swaps its systems for the new ones, and keeps their fields and the entities. It doesn't while it records or replays.
- **Build the whole game after any other change,** such as to a component's or a system's fields, or to code that the game calls itself. A game that's running refuses changed fields and says so in the log.
- **A published game has no library,** and neither does one in a browser or with .NET.

## Going back

A `WorldCopy` keeps a world as it was, in memory, so that a game can go back to it, such as to look at a bug again:

```csharp
var copy = WorldCopy.Create(Memory.Allocator);
world.Save(copy);
var savedClock = clock;

world.Restore(copy);
clock = savedClock;

copy.Destroy();
```

- **After `Restore`, the same input gives the same game.** An `Entity` from before the save is alive again, and one that was made after it isn't. Forget those that are kept outside of the world, because a new entity can get the same `Entity`.
- **`Save` replaces what the copy had.** A copy is only for the world that was saved, in the same run of the game, and `copy.IsOf(world)` says whether it is. Restoring another world is a failed check.
- **Save and restore between two progresses,** not in a system.
- **A singleton or a system that's marked [`[NotState]`](02-input.md#checking-that-a-replay-plays-the-same) stays as it is,** and so do marked fields. A component is restored with its marked fields.
- **What a component, a singleton or a system made isn't copied,** such as the items of an array. Don't destroy what a saved component made while the copy is used, and destroy what was made after the save before you restore.
- **What's outside of the world is the game's to keep,** such as its [clock](03-time.md).

## Sending a world

`Write` adds a world to an array of bytes, which another run of the same game reads, such as one on another computer, or the next time it's played:

```csharp
var bytes = ArrayBounded.Create<byte>(Memory.Allocator, world.CountBytes());
world.Write(bytes);

var read = otherWorld.Read(bytes.AsSpan());
bytes.Destroy();
```

- **Make the world that reads as the other one was made,** with the same systems, and then `Read`. Its entities, singletons and systems are then those that were written, and the same input gives the same game.
- **What's marked [`[NotState]`](02-input.md#checking-that-a-replay-plays-the-same) isn't sent.** The world that reads keeps its own, also on an entity that both worlds have. So check that it has the same map, for example.
- **`Read` returns an error for bytes that are damaged,** or from a version of the game with other components, fields or systems, and the world stays as it was. It doesn't notice a version that only does something else with them.
- **It can't check what a value means to the game,** such as a number that's used as an index. Read only what comes from a player you trust.
- **Write and read between two progresses,** as with a copy.
- **`Read` needs more memory for a moment,** from the entities budget: about as much as the world and its bytes.

## Inspecting

A tool reads a world with functions that a game can call too, such as `WorldList.Read`, `world.GetTable`, `world.TryGetRow`, which finds an entity's table and row, and `world.InspectSingleton`, which shows a singleton's fields with an `IEntityFieldEditor`.

It sees a component's fields and properties that the game's code can read, not private ones, and can edit the ones it can change:

- **Editable:** an `int`, a `float`, a `bool`, a `Vector2`, a `Vector3` or an enum.
- **Read-only:** other numbers, other vectors, entities by their number, `readonly` fields, and properties without a `set` or with an `init`.
