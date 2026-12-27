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
| `QueueFixed<T>`, `QueueDynamic<T>` | `Queue<T>` |
| `DequeFixed<T>`, `DequeDynamic<T>` | A queue that's added to and removed from at both ends |
| `ObjectPool<T>` | A list of objects that other objects refer to |
| `HashSetFixed<T, THashKey>`, `HashSetDynamic<T>` | `HashSet<T>` |
| `HashMapFixed<TKey, TValue, THashKey>`, `HashMapDynamic<TKey, TValue>` | `Dictionary<TKey, TValue>` |

An `ArrayBounded…` or a `…Fixed<…>` collection never grows: adding to a full one fails a check, which ends the game. Except for inline arrays and [arrays on a stack](#arrays-on-a-stack), make one with `Create` and an allocator, and free it with `Destroy()`:

```csharp
var enemies = ArrayBounded.Create<Enemy>(Memory.Allocator, 256);
var scores = HashMapDynamic.Create<int, int, HashKey<int>>(Memory.Allocator);

_ = enemies.Add(new Enemy());
_ = scores.Set(playerId, 10);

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
- Arrays, queues, deques and object pools give their items by `ref`, and a map gives its values by `ref`, so you can change them in place.
- Adding to an array never moves its items, so a `ref` to one stays good until another is inserted or removed. To keep track of one item, put it in an [object pool](#object-pools) and keep its id.
- Adding to any other `…Dynamic` collection can move its items, so don't keep a `ref` or a `Span<T>` from before. Moving them takes time, so pass `Create` a capacity that's usually enough.
- An array checks the index each time, as in `enemies[index]`, so take its `AsSpan()` once for a loop over many items.
- How large an array can get is one of DNA's [limitations](../01-start-here/01-getting-started.md#limitations).
- Collections have no locks. Don't change one on a thread while another thread uses it.

## Adding many items

A loop that adds many items to an `ArrayDynamic` is up to three times as fast with an adder:

```csharp
var adder = nearEnemies.BeginAdding();
foreach (ref readonly var enemy in enemies)
{
    if (enemy.Distance < farthest)
    {
        _ = adder.Add(enemy);
    }
}

adder.End();
```

- Use the array again after `End()`. Until then, that fails a check.
- Pass an adder by `ref`, because the array doesn't get what's added with a copy.
- `AddMany` adds a number of items at once. They're zero, and it returns a span of them to fill, as in `var heights = items.AddMany(count)`.

## Arrays on a stack

An array that's only needed for a moment is made fastest on `Memory.Stack`, on top of the arrays that are there already:

```csharp
var near = Memory.Stack.CreateArrayBounded<Enemy>(enemies.Count);
var hit = Memory.Stack.CreateArrayBounded<Enemy>(enemies.Count);
_ = near.Add(enemy);
_ = hit.Add(enemy);

hit.Destroy();
near.Destroy();
```

- The array on top is destroyed first. Destroying another one fails a check.
- A system destroys its arrays there before its `Run` ends.
- A stack is for one thread at a time. Each thread has its own `Memory.Stack`, so a [parallel system](12-entities.md#systems) can use that.
- `Memory.Stack` keeps its memory until the game ends, so make a large array that's only needed once with `ArrayBounded.Create`.
- Arrays that live longer can share a stack of their own, from `MemoryStack.Create(Memory.Allocator)`. Destroying it destroys them too.

## Inline arrays

An inline array keeps its items in the struct that has it, such as a component. Use one for many things with a few items: even an empty `ArrayDynamic` takes [kilobytes or more](../01-start-here/01-getting-started.md#limitations). `[ArrayFixed]` turns a struct into an array of its field, and says how many items it has:

```csharp
[ArrayFixed(8)]
internal struct BackpackSlots
{
    private Item _first;
}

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

## Object pools

An object pool is for things that come and go while others refer to them, such as a missile that follows an enemy. Adding an item gives an `Id<T>`, which finds that item until it's removed, and never the item that takes its place:

```csharp
var enemies = ObjectPool.Create<Enemy>(Memory.Allocator, 256);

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
- When a pool is full, `Add` fails a check. In a build without checks, it gives an id that's `IsNone`.
- Only use an id with the pool that gave it. Another pool of the same type can't always tell that it isn't its own.

## Deques

A deque is added to and removed from at both ends. `DequeFixed<T>` suits a history that keeps the last items, such as a graph of the last two years:

```csharp
var temperatures = DequeFixed.Create<float>(Memory.Allocator, 720);

if (temperatures.IsFull)
{
    _ = temperatures.PopFront();
}

_ = temperatures.PushBack(temperature);

var newest = temperatures.PeekBack();
var oldest = temperatures[0];

temperatures.Destroy();
```

- `PushBack` and `PushFront` add an item at the back or the front, and `PopBack` and `PopFront` take one away.
- When a `DequeFixed<T>` is full, pushing fails a check, so pop first to make room. `Reserve` makes room in a `DequeDynamic<T>` beforehand.
- `deque[0]` is the front, and `deque[deque.Count - 1]` is the back. `foreach` goes from the front to the back.
- `AsSpans` gives the items as two spans, from the front. The second is empty unless the items go round the end of the deque's memory. [`Ui.Plot`](10-ui.md#widgets) takes either deque as it is.

## Fixed maps and sets

`HashMapFixed<TKey, TValue, THashKey>` is a map for as many keys as it's made for, and `HashSetFixed<T, THashKey>` is a set for as many items. Adding a key to the map never moves a value, so a `ref` to one stays good:

```csharp
var states = HashMapFixed.Create<uint, Vector2, HashKey<uint>>(Memory.Allocator, 4096);
_ = states.Set(id, new Vector2(1, 0));
ref var state = ref states.GetValueRefOrNullRef(id);

var selected = HashSetFixed.Create<uint, HashKey<uint>>(Memory.Allocator, 256);
_ = selected.Add(id);
```

- `Capacity` is the count it was made with, and `IsFull` says when it has that many. A key that's there can still be set.
- A new key in a full map, or a new item in a full set, fails a check. Ask `IsFull` first where being full isn't a bug.
- Removing a key can move the values of other keys, in either map, so don't keep a `ref` to a value after a `Remove`.
- Each always names its [hash key](#hash-keys). A key that hashes itself is named twice, as in `HashMapFixed<TileKey, Tile, TileKey>` and `HashSetFixed<TileKey, TileKey>`.

## Hash keys

Maps and sets compare and hash their keys with an `IHashKey<T>`. A struct that's made to be a key implements it for itself, as `StringInline`, `Id<T>` and `Entity` do:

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

var tiles = HashMapDynamic.Create<TileKey, Tile>(Memory.Allocator);
```

For any other key, name the `IHashKey<T>` to use as the last type parameter. `HashKey<T>` is the one for whole numbers, such as `HashMapDynamic<int, int, HashKey<int>>` and `HashSetDynamic<int, HashKey<int>>`. Write your own to hash a type that you can't change, or to hash one type in a different way.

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
