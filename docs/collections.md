# Collections

DNA Framework's collections keep unmanaged structs in an allocator's memory. Use them in place of .NET's, which the garbage collector manages:

| Collection | In place of | When it's full |
| --- | --- | --- |
| `NativeArrayFixed<T>` | An array with a count | Adds nothing, and fails a check |
| `NativeArrayDynamic<T>` | `List<T>` | Grows to at least twice its size |
| `NativeQueue<T>` | `Queue<T>` | Grows to at least twice its size |
| `NativeHashSet<T>` | `HashSet<T>` | Grows to at least twice its size |
| `NativeHashMap<TKey, TValue>` | `Dictionary<TKey, TValue>` | Grows to at least twice its size |

Make one with `Create` and an allocator, and free it with `Destroy()`:

```csharp
var enemies = NativeArrayDynamic.Create<Enemy>(Memory.Allocator);
var scores = NativeHashMap.Create<int, int>(Memory.Allocator);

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

- `Create` can fail, such as when there's no memory left. Then `IsAlive` is `false`, and using the collection for anything but `IsAlive` and `Destroy()` ends the game. In Debug builds, the log says why.
- A collection is a small handle. A copy of it is the same collection, so you can pass it by value. Don't use any copy after `Destroy()`.
- Arrays and queues give their items by `ref`, and a map gives its values by `ref`, so you can change them in place. Adding to a collection can move its items, so don't keep a `ref` or a `Span<T>` from before.
- The items of a set, the keys of a map, and the items of an array that you search with `IndexOf` or `Contains` have to be `IEquatable<T>`.
- Using a collection makes no garbage. Growing allocates memory, so for a collection that's used while a game plays, pass `Create` the capacity that it needs.
- Collections have no locks. Don't change one on a thread while another thread uses it.
