# Collections

DNA Framework's collections keep unmanaged structs in an allocator's memory. Use them in place of .NET's, which the garbage collector manages:

| Collection | In place of .NET's | When it's full |
| --- | --- | --- |
| `ArrayFixed<T>` | `T[]`, with a count | Fails a check, which ends the game |
| `ArrayDynamic<T>` | `List<T>` | Grows to at least twice its size |
| `QueueFixed<T>` | `Queue<T>`, in a ring that never grows | Fails a check, which ends the game |
| `QueueDynamic<T>` | `Queue<T>` | Grows to at least twice its size |
| `DequeFixed<T>` | A queue that's added to and removed from at both ends, in a ring that never grows | Fails a check, which ends the game |
| `DequeDynamic<T>` | The same, in a ring that grows | Grows to at least twice its size |
| `ObjectPool<T>` | A list of objects that other objects refer to | Fails a check, which ends the game |
| `HashSetFixed<T, THashKey>` | `HashSet<T>`, for as many items as it's made for | Fails a check, which ends the game |
| `HashSetDynamic<T>` | `HashSet<T>` | Grows to at least twice its size |
| `HashMapFixed<TKey, TValue, THashKey>` | `Dictionary<TKey, TValue>`, for as many keys as it's made for | Fails a check, which ends the game |
| `HashMapDynamic<TKey, TValue>` | `Dictionary<TKey, TValue>` | Grows to at least twice its size |

A collection whose name ends in `Fixed` never grows, and one whose name ends in `Dynamic` grows when it's full, so its type says which it does. Make one with `Create` and an allocator, and free it with `Destroy()`:

```csharp
var enemies = ArrayDynamic.Create<Enemy>(Memory.Allocator);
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

- `Create` can fail, such as when there's no memory left. Then `IsAlive` is `false`, and using the collection for anything but `IsAlive` and `Destroy()` ends the game. The [log](07-logging.md) says why.
- A collection is small: a copy of it is the same collection, so you can pass it by value. Don't use any copy after `Destroy()`.
- Destroy every collection before the game ends. When it ends, a check fails for memory that was never given back, and the log lists where it came from.
- Arrays, queues, deques and object pools give their items by `ref`, and a map gives its values by `ref`, so you can change them in place. Adding to a collection whose name ends in `Dynamic` can move its items, as it grows, so don't keep a `ref` or a `Span<T>` from before. A collection whose name ends in `Fixed`, and an object pool, never move theirs. To keep track of one item, put it in an [object pool](#object-pools) and keep its id.
- The items of an array that you search with `IndexOf` or `Contains` have to be `IEquatable<T>`.
- An array checks the index each time, as in `enemies[index]`. On an Apple M4, with Zero C#, that takes about 1 nanosecond, and about 0.6 through the array's `AsSpan()`, so take the span once for a loop over many items.
- Using a collection makes no garbage. Growing allocates memory, so for a collection that's used while a game plays, pass `Create` the capacity that it needs.
- Collections have no locks. Don't change one on a thread while another thread uses it.

## Object pools

An object pool is for things that come and go while others refer to them, such as a missile that follows an enemy. Adding an item gives an `Id<T>`, which finds that item until it's removed. A new item can take its place in memory, but the old id doesn't find the new one:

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

- An id is 8 bytes, so it's cheap to keep in other structs. A `default` one is no item, and `IsNone` is `true` for it.
- Asking for an item that was removed, as in `enemies.Get(target)`, ends the game. Check with `Contains` first if the item may be gone.
- A pool never moves its items and never grows. When it's full, `Add` fails a check. In a build without checks, it gives an id that's `IsNone`.
- You can remove items in a `foreach` over the pool.
- Only use an id with the pool that gave it. Another pool of the same type can't always tell that it isn't its own.
- An id can be the key of a map or a set, such as `HashMapDynamic<Id<Enemy>, int>`.

## Deques

A deque keeps its items in a ring in an array, so pushing and popping at either end doesn't move the others. `DequeFixed<T>`'s array never grows, which suits a history that keeps the last items, such as a graph of the last two years:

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

`DequeDynamic<T>` grows when it's full, as `ArrayDynamic<T>` does, and `Reserve` makes room beforehand.

- `PushBack` and `PushFront` add an item at the back or the front, and `PopBack` and `PopFront` take one away. When a `DequeFixed<T>` is full, pushing fails a check, so pop first to make room.
- `deque[0]` is the front, and `deque[deque.Count - 1]` is the back.
- `foreach` goes from the front to the back.
- `AsSpans` gives the items as two spans, from the front: the second is empty unless the items go round the end of the array. [`Ui.PlotLines`](10-ui.md#widgets) takes either deque as it is.

## Fixed maps and sets

`HashMapFixed<TKey, TValue, THashKey>` is a map for as many keys as it's made for, and `HashSetFixed<T, THashKey>` is a set for as many items. Each takes its memory once, so adding a key to the map never moves a value, and a `ref` to one stays good:

```csharp
var states = HashMapFixed.Create<uint, Vector2, HashKey<uint>>(Memory.Allocator, 4096);
_ = states.Set(id, new Vector2(1, 0));
ref var state = ref states.GetValueRefOrNullRef(id);

var selected = HashSetFixed.Create<uint, HashKey<uint>>(Memory.Allocator, 256);
_ = selected.Add(id);
```

- `Capacity` is the count it was made with, and `IsFull` says when it has that many. A key that's there can still be set.
- A new key in a full map, or a new item in a full set, fails a check, so ask `IsFull` first where being full isn't a bug.
- Removing a key can move the values of other keys, in either map, so don't keep a `ref` to a value after a `Remove`.
- A map's memory is a slot for each key and at least a third more, rounded up to a power of two: 4,096 values of 8 bytes with a `uint` for a key take 160 KB.
- Each always names its [hash key](#hash-keys). A key that hashes itself is named twice, as in `HashMapFixed<TileKey, Tile, TileKey>` and `HashSetFixed<TileKey, TileKey>`.

The [`Ui`](10-ui.md#limits) keeps its widgets' state in a fixed map.

## Hash keys

Maps and sets compare and hash their keys with an `IHashKey<T>`. A struct that's made to be a key implements it for itself, as `StringName`, `Id<T>` and `Entity` do:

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

For any other key, name the `IHashKey<T>` to use as the last type parameter. `HashKey<T>` is the one for whole numbers, of 1, 2, 4 or 8 bytes, such as `HashMapDynamic<int, int, HashKey<int>>` and `HashSetDynamic<int, HashKey<int>>`. Write your own to hash a type that you can't change, or to hash one type in a different way.

Keys that are equal must have the same hash. The map mixes the hash's bits itself, so `GetHash` only has to tell keys apart. Don't use .NET's `HashCode` or an address in it: they differ each time the game runs, and so would the order that `foreach` gives the entries in.

## Sorting

`Sorting.SortByKey` sorts keys from the smallest to the largest, and moves each key's item with it. A key is a `ulong` that the game makes so that what comes first has the smaller one, such as a depth in its high bits and an id in its low bits:

```csharp
Sorting.SortByKey(keys, items);
Sorting.SortByKey(keys, items, keysScratch, itemsScratch);
```

- **Without scratch memory,** it's a heapsort, which needs no other memory. Items with the same key can change places.
- **With scratch memory,** a span for the keys and one for the items, each at least as long as the keys, it's a radix sort: it goes through the keys once for each of their 8 bytes, and skips a byte that's the same in every key. Items with the same key keep their order. It's the faster of the two for many keys: [DNA Engine 2D](16-engine-2d.md#what-it-measured) orders 10,000 sprites with it in 0.16 milliseconds, where the heapsort took 0.52.
- **Both sort the spans they're given** and make no garbage.
- **There's one key for each item.** A different count, or scratch memory that's too short, is a [failed check](07-logging.md#checks).
