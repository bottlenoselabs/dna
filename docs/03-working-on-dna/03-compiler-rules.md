# Compiler rules

DNA's own analyzers add rules for C# that the compiler doesn't have. Each rule is a warning, and an error with `CI=true`, except `DnaGame0024` and the entity rules, which are always errors.

## Game code rules

The game code rules keep C# to what doesn't need the garbage collector, exceptions or `finally`.

- **What to use:** structs, ref structs and static classes, UTF-8 text, `Span<T>`, memory from DNA Framework's allocators, and function pointers.
- **Where they're on:** in games built on `src/cs/build/Game`, and in DNA Framework. That's where `IsEnabledGameCodeRules` is `true`.
- **What isn't checked:** generated code, constants such as `const string`, attributes, and the signatures of `Equals` and `GetHashCode` overrides.

| Rule | What it finds |
| --- | --- |
| `DnaGame0001` | A class that isn't static. Attributes are allowed |
| `DnaGame0002` | `object` or `dynamic` |
| `DnaGame0003` | A C# string: its type, a literal, an interpolated string, `nameof`, or what a method or property from another assembly gives |
| `DnaGame0004` | An array: its type, `new T[]`, a collection expression that makes one, or a `params` array |
| `DnaGame0005` | A class or interface from `System.Collections`, such as `List<T>` or `Dictionary<TKey, TValue>`, a collection from `System.Collections.Immutable`, such as `ImmutableArray<T>`, and `System.Text.StringBuilder`. `EqualityComparer<T>` and `Comparer<T>` are allowed. Use [DNA's collections](../02-making-a-game/05-collections.md) |
| `DnaGame0006` | LINQ |
| `DnaGame0007` | A delegate, a lambda, or a method used as a delegate. Function pointers, `delegate*`, are allowed |
| `DnaGame0008` | Boxing: a struct converted to `object` or an interface |
| `DnaGame0009` | `async`, `await`, an iterator with `yield`, or a task |
| `DnaGame0010` | `throw` |
| `DnaGame0011` | `new` of a class |
| `DnaGame0012` | A copy of a struct larger than 16 bytes |
| `DnaGame0013` | Code that compiles to a `finally` block: `finally`, `using`, `lock`, and `foreach` over an enumerator that's disposable, a class or an interface. `foreach` over an array or a span is fine |
| `DnaGame0014` | A type that implements `IDisposable` or `IAsyncDisposable`, or a ref struct with a public `Dispose()` |
| `DnaGame0015` | A call to `Equals(object)`, `GetHashCode()` or `System.HashCode` |
| `DnaGame0016` | A math function whose result can differ between computers, such as `MathF.Sin`, `Math.Pow` or `float.Lerp` |
| `DnaGame0017` | A vector, quaternion, plane or matrix type from `System.Numerics` |
| `DnaGame0018` | A static field larger than 64 bytes, also one that's `readonly` or behind a property |
| `DnaGame0019` | A static field that can change, in a project with a [plugin](../02-making-a-game/14-plugins.md) or a [system](../02-making-a-game/12-entities.md#systems) |
| `DnaGame0020` | A `ref` or a span that's used after its item was removed or moved, or, outside a system, after entities changed |
| `DnaGame0021` | A public function that ends such a `ref`, and isn't marked `[EndsRef]` |
| `DnaGame0022` | A public function that reads an `in` parameter, a `ReadOnlySpan<T>` or a `StringSpan` after it changed entities |
| `DnaGame0023` | A random number from .NET: a call to `Random`, `RandomNumberGenerator`, `Guid.NewGuid` or `Guid.CreateVersion7` |
| `DnaGame0024` | A [draw job](../02-making-a-game/01-game.md#drawing-beside-the-next-update) that uses entities: a `World`, `WorldList`, `Entity`, `EntityQuery` or `EntityTable` |

- **`DnaGame0012`.** A copy is a struct that's already somewhere, such as a local, a parameter or a field. It's copied when it's assigned, passed without `ref`, `in` or `ref readonly`, returned, or used in `foreach` without `ref`. Making a struct, with `new` or `default`, isn't a copy.
- **To allow copies of a struct,** mark it `[AllowCopy]`. For a struct from another assembly, add `[assembly: AllowCopy(typeof(TheStruct))]`.
- **`DnaGame0013` and `DnaGame0014`.** Write the code that a `finally` block would run before each `return`. What has to be freed has a `Destroy()` method that the game calls.
- **`DnaGame0015`.** To compare, use `==` or an `Equals` that takes the same type, from `IEquatable<T>`. To hash a map's key, use [`IHashKey<T>`](../02-making-a-game/05-collections.md#hash-keys).
- **`DnaGame0016`.** Use [`Maths`](../02-making-a-game/04-maths.md) instead.
- **`DnaGame0017`.** Use DNA's types, which have the same names. See [Maths](../02-making-a-game/04-maths.md#vectors-quaternions-and-matrices).
- **`DnaGame0018`.** Use DNA's [memory](../02-making-a-game/05-collections.md) instead.
- **`DnaGame0019`.** Keep it in a component or a singleton, or for a plugin in the struct that its [`StateType`](../02-making-a-game/14-plugins.md#writing-one) gives.
- **`DnaGame0020`.** Use the `ref` before the change, take it again after it, or copy its item first.
  - To remove items in a loop, go through them by index, from the last.
  - The arrays of two items, such as two armies' soldiers, count as one. A function that's given both arrays by value tells them apart.
  - What an interface or a function pointer calls isn't checked.
- **`DnaGame0021`.** Put `[EndsRef]` on the parameter whose items the function moves or removes, or on the function if they're its struct's own.
- **`DnaGame0022`.** What's given can be part of an entity, which moves. Copy it first, or take it by value.
- **`DnaGame0023`.** Use [`RandomGenerator`](../02-making-a-game/04-maths.md#random-numbers), so that a replay gets the same numbers.
- **`DnaGame0024`.** Copy what the job draws into the frame's memory, without any `Entity` in it.
  - It's checked in the job's fields and what they hold, and in the code that its `Draw` calls in the same project.
  - What an interface or a function pointer calls isn't checked.

Games can't use `unsafe` code: `src/cs/build/Game` turns it off.

DNA Framework compiles with C# 15's [updated memory safety rules](https://github.com/dotnet/csharplang/blob/main/proposals/unsafe-evolution.md), as Zero C# does:

- **Using a pointer is fine,** but reading or writing through one needs an `unsafe` block. Keep the block to the lines that need it.
- **A method marked `unsafe`** must be called from an `unsafe` block too. So mark only what the caller has to get right, such as an operating system function that takes a pointer.
- **An `extern` function** is marked `safe` or `unsafe`.
- **`unsafe` on a type** is an error.

## Entity rules

These check the structs that a game uses with its [entities](../02-making-a-game/12-entities.md#components). They're errors, because the game would fail when it ran the code.

| Rule | What it finds |
| --- | --- |
| `DnaEntities0001` | A struct used as two of a component, a tag, a relationship, a system and a parallel system. For example, one that's given a value with `Set` in one place and added with `Add<T>()` in another |
| `DnaEntities0002` | A tag or a relationship with fields, which would never be kept, as they have no value |
| `DnaEntities0003` | A component or a system with a field that a [replay can't check](../02-making-a-game/02-input.md#checking-that-a-replay-plays-the-same), such as a pointer. Mark it with `[NotState]` |

A struct used through a type parameter, such as `Set(default(T))` in a generic method, isn't checked here: the world checks it when the game runs.

## Readability rules

These check all of DNA's C#, except generated code.

| Rule | What it finds |
| --- | --- |
| `DnaReadability0001` | 3 or more parameters that aren't each on their own line |
| `DnaReadability0002` | 2 or more properties of a new object that aren't each on their own line |
| `DnaReadability0003` | An object with 2 or more properties that's made inside a call |
| `DnaReadability0004` | A `foreach` over 2 or more calls, such as `world.Query<Orbit>().Without<ChildOf>()`. Calls in its lambdas don't count |

`DnaReadability0001` checks methods, constructors, types, delegates, local functions and indexers. Lambdas and calls aren't checked:

```csharp
public static Mesh CreateGrid(
    Vector2 size,
    int columns,
    int rows)
```

`DnaReadability0002` and `DnaReadability0003` check `new` and `with`:

```csharp
var appOptions = new AppOptions
{
    Id = "my-studio.my-game"u8,
    Title = "My game"u8,
    Width = 1280,
    Height = 720
};
return App.Run<MyGame>(appOptions);
```

An object inside another object can stay there, and so can one where no local variable is possible, such as in a field's value or in `base(...)`. Collections, such as `{ 1, 2, 3 }`, aren't checked.

Editors can fix the first three. To fix a whole solution at once, do this for each rule:

```bash
dotnet format analyzers src/cs/bottlenoselabs.Dna.slnx --diagnostics DnaReadability0001 --severity warn
```

The fix for `DnaReadability0003` names the variable after its type, so you may want a better name. It leaves an object where it is when moving it could change the order in which code runs.

## Platform rules

These check all of DNA's C#, except generated code. A file whose name ends with a platform, such as `Files.Windows.cs`, holds code for that platform, as [CODE-7](02-handbook.md#code) says. `.Unix.cs` is for Linux and macOS.

| Rule | What it finds |
| --- | --- |
| `DnaPlatform0001` | A method, property or constructor in a platform's file that isn't marked `[SupportedOSPlatform]` for that platform |
| `DnaPlatform0002` | A native function, with `[LibraryImport]` or `[DllImport]`, that isn't in a `Dna.Framework.Bedrock` project. Tests and the scripts in `src/cs/scripts` can have their own |
| `DnaPlatform0003` | A use of Bedrock's functions, structs or constants for the operating system or a driver, from code that doesn't wrap them. `Process` and `TargetPlatform` are for everyone |

Mark the member, or a type around it, with its platform. A `.Unix.cs` file needs both, or only the one that a member is for:

```csharp
[SupportedOSPlatform("linux")]
[SupportedOSPlatform("macos")]
private static nint OpenOnUnix(ReadOnlySpan<byte> path)
```

Then .NET's own `CA1416` checks every call. Ask `TargetPlatform` first, and name each platform:

```csharp
if (TargetPlatform.IsWindows)
{
    CloseOnWindows(file);
}
else if (TargetPlatform.IsUnix)
{
    CloseOnUnix(file);
}
```

A test of one platform's code is marked for that platform too. It still runs on every computer.

When you get `DnaPlatform0003`, use a module that wraps it, such as [Files](../02-making-a-game/06-files.md). A new module that wraps the operating system is added to the lists in `BedrockCallAnalyzer`.

## Testing rules

These check DNA's tests, which are methods with `[Fact]` or `[Theory]`.

| Rule | What it finds |
| --- | --- |
| `DnaTesting0001` | A test whose name isn't `Given…_When…_Then…` or `When…_Then…`, as [TEST-11](02-handbook.md#testing) says |
| `DnaTesting0002` | A `[Collection]` without a `[CollectionDefinition]` in the same project that sets `DisableParallelization = true`. Its tests would run at the same time as other collections |

## Zero C# rules

These check all of DNA's C#, except generated code, for what Zero C# gets wrong.

| Rule | What it finds |
| --- | --- |
| `DnaZeroCSharp0001` | A method that returns a function pointer, `delegate*`. In Release, Zero C# can run the method twice when the function is called. An `unmanaged` one is fine |
| `DnaZeroCSharp0002` | A `[ThreadStatic]` field used in a function that isn't marked `[MethodImpl(MethodImplOptions.NoInlining)]`, or that returns a `ref` to it. In Release, Zero C# can keep using the old thread's field after a fiber moves to another thread |

For `DnaZeroCSharp0001`, call the function in the method itself. A local variable for the function pointer doesn't help, because the C# compiler can remove it. Neither does a property, or a cast of a number that a method returns: they can run twice too, and the rule doesn't find them.

For `DnaZeroCSharp0002`, use the field in a small function that never waits for a job. The rule doesn't check that it doesn't wait.

## Adding a rule

A rule that a computer can check is an analyzer, as [CODE-13](02-handbook.md#code) says. Use the first of these that can check it:

1. An analyzer that's built into .NET. Turn it on in `build/CodeAnalysis/CodeAnalysis.globalconfig`, as a `warning`.
2. Our own, in `production/analyzers`: `Dna.Analyzers` has the `DnaReadability`, `DnaPlatform`, `DnaTesting` and `DnaZeroCSharp` rules for all C# code, and `Dna.Analyzers.Game` has the `DnaGame` rules for game code. Add it to the project's `AnalyzerReleases.Unshipped.md` and to this page. `DnaEntities` rules come from DNA Framework's source generator, in `production/framework/Dna.Framework.Generators`, which has its own `AnalyzerReleases.Unshipped.md`.

Never change or reuse the number of a rule that was released, because it's in people's `.editorconfig`.
