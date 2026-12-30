# Collections

Use DNA Framework's collections in place of .NET's, which the garbage collector manages. They hold unmanaged structs, in an allocator's memory or in [the struct that has them](#inline-arrays).

Decide how many items a collection needs before you make it. A `…Dynamic` one grows, so it's only for when nothing says how many there will be. For an array, use the first of these that fits:

| Array | How many items it has |
| --- | --- |
| [`[ArrayFixed]`](#inline-arrays) | A few, and always as many as its type says |
| [`ArrayBoundedInline<T, TItems>`](#inline-arrays) | A few, and up to as many as its type says |
| `ArrayFrozen<T>` | Always as many as it's made with. The items can change |
| `ArrayBounded<T>` | Up to as many as it's made with |
| `ArrayDynamic<T>` | As many as are added |

The other collections:

| Collection | In place of .NET's |
| --- | --- |
| [`QueueBoundedInline<T, TItems>`](#queues) | `Queue<T>` |
| `ObjectPoolBounded<T>` | A list of objects that other objects refer to |
| [`HashMapBounded<TKey, TValue>`](#maps) | `Dictionary<TKey, TValue>`, or `HashSet<T>` if only the keys are used |

A `…Bounded…` collection never grows: adding to a full one fails a check, which ends the game. Except for inline arrays, [queues](#queues) and [arrays on a stack](#arrays-on-a-stack), make one with `Create` and an allocator, and free it with `Destroy()`:

```csharp
var enemies = ArrayBounded.Create<Enemy>(Memory.Allocator, 256);
var scores = HashMapBounded.Create<HashKey<int>, int>(Memory.Allocator, 8);

_ = enemies.Add(new Enemy());
_ = scores.Set(new(playerId), 10);

foreach (ref var enemy in enemies)
{
    enemy.Position += enemy.Velocity * deltaTime;
}

foreach (var entry in scores)
{
    entry.Value += 1;
}

enemies.Destroy();
scores.Destroy();
```

- Making one can fail, such as when there's no memory left. Then `IsAlive` is `false`, and adding or using items ends the game. The [log](07-logging.md) says why.
- A copy of a collection that isn't inline is the same collection, so pass it by value. Don't use any copy after `Destroy()`.
- Destroy every collection made with `Create` before the game ends. Otherwise a check fails for its memory, and the log lists where it came from.
- Arrays, queues and object pools give their items by `ref`, and a map gives its values by `ref`, so you can change them in place.
- C# checks that a `ref` or a span, such as a string's text, doesn't outlive the variable that has the array or string. To return one from an array or string that a function is given, take it by `in`. To return one from an array or string in your own struct, mark the function `[UnscopedRef]`.
- Adding to an array never moves its items, so a `ref` to one stays good until another is inserted or removed. Using it after that is a warning, [`DnaGame0020`](../03-working-on-dna/03-compiler-rules.md#game-code-rules). To keep track of one item, put it in an [object pool](#object-pools) and keep its id.
- An array checks the index each time, as in `enemies[index]`, so take its `AsSpan()` once for a loop over many items.
- How large an array can get is one of DNA's [limitations](../01-start-here/01-getting-started.md#limitations).
- Collections have no locks. Don't change one on a thread while another thread uses it.

## Arrays on a stack

An `ArrayBounded`, an `ArrayFrozen`, a `StringBounded` or a `HashMapBounded` that's only needed for a moment is made fastest on `Memory.LocalStack`, on top of what's there already:

```csharp
var near = Memory.LocalStack.CreateArrayBounded<Enemy>(enemies.Count);
var hit = Memory.LocalStack.CreateArrayBounded<Enemy>(enemies.Count);
_ = near.Add(enemy);
_ = hit.Add(enemy);

hit.Destroy();
near.Destroy();
```

- What's on top is destroyed first. Destroying another one fails a check.
- A system destroys what it made there before its `Run` ends.
- A stack is for one thread at a time. Each thread has its own `Memory.LocalStack`, so a [parallel system](12-entities.md#systems) can use that.
- Text whose length isn't known before is a `StringBuilder`, from `Memory.LocalStack.CreateStringBuilder()`. Add to it only while it's on top: otherwise a check fails.
- `Memory.LocalStack` keeps its memory until the game ends, so make a large array that's only needed once with an allocator.
- What's needed until the frame is finished goes in [`frame.MemoryCpu`](01-game.md), which is emptied then.
- What lives longer can share a stack of its own, from `MemoryStack.Create(Memory.Allocator)`. Destroying it destroys what is on it.
- `Clear()` on such a stack destroys what is on it but keeps the memory, for what's made again in each frame.

## Inline arrays

An inline array keeps its items in the struct that has it, such as a component. Use one for many things with a few items: even an empty `ArrayDynamic` takes [kilobytes or more](../01-start-here/01-getting-started.md#limitations). `[ArrayFixed]` makes a `partial` struct an array, with its items' type and count:

```csharp
[ArrayFixed<Item>(8)]
internal partial struct BackpackSlots;

internal struct Backpack
{
    public ArrayBoundedInline<Item, BackpackSlots> Items;
}

ref var backpack = ref entity.Get<Backpack>();
_ = backpack.Items.Add(new Item { Weight = 3 });
```

- An `[ArrayFixed]` struct always has all its items. Use it by itself for a count that never changes: index it, or take a span to loop over it, as in `Span<Item> items = slots`.
- An `ArrayBoundedInline` starts empty. It takes the memory of all the items that fit, even then.
- A `default` one is ready to use.
- A copy has its own items, so pass it by `ref` to change it.

## Queues

A `QueueBoundedInline` is an [inline array](#inline-arrays) whose items leave in the order they came. It suits a history that keeps the last items, such as a graph of the last two years:

```csharp
[ArrayFixed<float>(720)]
internal partial struct TemperatureDays;

internal struct History
{
    public QueueBoundedInline<float, TemperatureDays> Temperatures;
}

ref var temperatures = ref world.Get<History>().Temperatures;
if (temperatures.IsFull)
{
    _ = temperatures.Dequeue();
}

_ = temperatures.Enqueue(temperature);

var newest = temperatures.PeekBack();
var oldest = temperatures.Peek();
```

- When a queue is full, `Enqueue` fails a check, so dequeue first to make room.
- `queue[0]` is the oldest item, and `queue[queue.Count - 1]` is the newest. `foreach` goes from the oldest to the newest.
- `AsSpans` gives the items as two spans, from the oldest. The second is empty unless the items go round the end of the queue's memory. [`StudioUi.Plot`](10-ui.md#widgets) takes a queue as it is.

## Object pools

An object pool is for things that come and go while others refer to them, such as a missile that follows an enemy. Adding an item gives an `Id<T>`, which finds that item until it's removed, and never the item that takes its place:

```csharp
var enemies = ObjectPoolBounded.Create<Enemy>(Memory.Allocator, 256);

var target = enemies.Add(new Enemy { Health = 100 });

if (enemies.Contains(target))
{
    enemies.Get(target).Health -= 10;
}

foreach (var entry in enemies)
{
    if (entry.Value.Health <= 0)
    {
        _ = enemies.Remove(entry.Id);
    }
}

enemies.Destroy();
```

- A `default` id is no item, and `IsNone` is `true` for it.
- Asking for an item that was removed, as in `enemies.Get(target)`, ends the game. Check with `Contains` first if the item may be gone.
- An id from another pool is no item either, even if both pools have the same type.

## Maps

`HashMapBounded<TKey, TValue>` is a map for as many keys as it's made for. Adding a key to the map never moves a value, so a `ref` to one stays good:

```csharp
var states = HashMapBounded.Create<HashKey<uint>, Vector2>(Memory.Allocator, 4096);
_ = states.Set(new(id), new Vector2(1, 0));
ref var state = ref states.GetValueRefOrNullRef(new(id));
```

- `Capacity` is the count it was made with, and `IsFull` says when it has that many. A key that's there can still be set.
- A new key in a full map fails a check. Ask `IsFull` first where being full isn't a bug.
- Removing a key can move the values of other keys, so don't keep a `ref` to a value after a `Remove`.

## Hash keys

A map's key is a struct that implements `IHashKey<T>` for itself, as `StringInline`, `Id<T>` and `Entity` do:

```csharp
internal readonly struct TileKey(int x, int y) : IHashKey<TileKey>
{
    private readonly int _x = x;
    private readonly int _y = y;

    public static bool AreEqual(in TileKey left, in TileKey right)
    {
        return left._x == right._x && left._y == right._y;
    }

    public static ulong GetHash(in TileKey key)
    {
        return ((ulong)(uint)key._x << 32) | (uint)key._y;
    }
}

var tiles = HashMapBounded.Create<TileKey, Tile>(Memory.Allocator, 1024);
```

`HashKey<T>` is a key that holds a whole number, its `Value`. For a type that you can't change, or to hash one type in a different way, write a key that holds it.

- Keys that are equal must have the same hash.
- `GetHash` only has to tell keys apart: the map mixes the hash's bits itself.
- Don't use .NET's `HashCode` or an address in it. They differ each time the game runs, and so would the order that `foreach` gives the entries in.

## Sorting

`Sorting.SortByKey` sorts keys from the smallest to the largest, and moves each key's item with it. A key is a `ulong` that the game makes. What comes first has the smaller key, such as a depth in its high bits and an id in its low bits:

```csharp
Sorting.SortByKey(keys, items);
Sorting.SortByKey(keys, items, keysScratch, itemsScratch);
```

- **Without scratch memory,** items with the same key can change places.
- **With scratch memory,** items with the same key keep their order, and many keys sort faster. It's a span for the keys and one for the items, each at least as long as the keys.
- **Both sort the spans they're given.**
- **There's one key for each item.** A different count, or scratch memory that's too short, is a [failed check](07-logging.md#checks).
