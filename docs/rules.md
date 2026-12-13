# Rules

DNA's own analyzers check what .NET's don't. Each rule is a warning by default when developing locally and an error with `CI=true` on GitHub Actions.

## Game code rules

With `IsEnabledGameCodeRules` set to `true`, the game code rules keep C# to what doesn't need the garbage collector, exceptions or `finally`: structs, ref structs and static classes, UTF-8 text, `Span<T>`, memory from DNA Framework's allocators, and function pointers. Games built on `src/cs/build/Game` have them on, and so do DNA Framework, DNA Platform and DNA GPU. Generated code, the arguments of attributes, constants such as `const string`, and the signatures of `Equals` and `GetHashCode` overrides aren't checked.

| Rule | What it finds |
| --- | --- |
| `DNAGAME0001` | A class that isn't static. Attributes are allowed |
| `DNAGAME0002` | `object` or `dynamic` |
| `DNAGAME0003` | A C# string: its type, a literal, an interpolated string, `nameof`, or what a method or property from another assembly gives |
| `DNAGAME0004` | An array: its type, `new T[]`, a collection expression that makes one, or a `params` array |
| `DNAGAME0005` | A class or interface from `System.Collections`, such as `List<T>` or `Dictionary<TKey, TValue>`, a collection from `System.Collections.Immutable`, such as `ImmutableArray<T>`, and `StringBuilder`. `EqualityComparer<T>` and `Comparer<T>` are allowed. Use [DNA's collections](collections.md) |
| `DNAGAME0006` | LINQ |
| `DNAGAME0007` | A delegate, a lambda, or a method used as a delegate. Function pointers, `delegate*`, are allowed |
| `DNAGAME0008` | Boxing: a struct converted to `object` or an interface |
| `DNAGAME0009` | `async`, `await`, an iterator with `yield`, or a task |
| `DNAGAME0010` | `throw` |
| `DNAGAME0011` | `new` of a class |
| `DNAGAME0012` | A copy of a struct larger than 16 bytes |
| `DNAGAME0013` | Code that compiles to a `finally` block: `finally`, `using`, `lock`, and `foreach` over an enumerator that's disposable, a class or an interface |
| `DNAGAME0014` | A type that implements `IDisposable` or `IAsyncDisposable`, or a ref struct with a public `Dispose()` |
| `DNAGAME0015` | A call to `Equals(object)`, `GetHashCode()` or `System.HashCode` |

`DNAGAME0012` finds copies of structs larger than 16 bytes, the most that x64 Linux and macOS, and every arm64 platform, pass in registers. A copy is a struct that's already somewhere, such as a local, a parameter or a field, being assigned, passed to a parameter without `ref`, `in` or `ref readonly`, returned, or used in `foreach` without `ref`. Making a struct, with `new` or `default`, isn't a copy. To allow copies of a struct, mark it `[AllowCopy]`, from `bottlenoselabs.Dna.Framework`. For a struct from another assembly, such as `Matrix4x4`, add `[assembly: AllowCopy(typeof(Matrix4x4))]`.

`DNAGAME0013` and `DNAGAME0014` go together, for [Zero C#](https://onurgumus.github.io/zero-csharp/), which has no `catch` or `finally`. `IDisposable` exists for `using`, and `using` is a `finally` block. Without exceptions, a `finally` block only runs code at the end of a scope, so write that code where it belongs: before each `return`. What has to be freed has a `Destroy()` method that the game calls. On .NET 10 and newer, `Span<T>`'s enumerator is disposable, so loop over a span with `for`.

`DNAGAME0015` finds calls that compile for every struct, but box the ones that don't override `object`'s methods, so they make garbage and are slow. DNA's own structs don't override them. To compare, use `==` or an `Equals` that takes the same type, from `IEquatable<T>`. A struct needs neither if nothing compares it. To hash a key for a map or a set, use [`IHashKey<T>`](collections.md#hash-keys).

## Code style rules

`DNASTYLE0001` checks all of DNA's C#. When a method, constructor, type, delegate, local function or indexer has 3 or more parameters, each has to be on its own line:

```csharp
public static Mesh CreateGrid(
    Vector2 size,
    int columns,
    int rows)
```

Lambdas and calls aren't checked. To fix a whole solution at once:

```bash
dotnet format analyzers src/cs/bottlenoselabs.Dna.slnx --diagnostics DNASTYLE0001 --severity warn
```
