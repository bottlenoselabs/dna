# Compiler Rules

DNA's own analyzers check what .NET's don't. Each rule is a warning by default when developing locally and an error with `CI=true` on GitHub Actions, except the entity rules, which are always errors.

## Game Code Rules

With `IsEnabledGameCodeRules` set to `true`, the game code rules keep C# to what doesn't need the garbage collector, exceptions or `finally`: structs, ref structs and static classes, UTF-8 text, `Span<T>`, memory from DNA Framework's allocators, and function pointers. Games built on `src/cs/build/Game` have them on, and so does DNA Framework. Generated code, constants such as `const string`, and the signatures of `Equals` and `GetHashCode` overrides aren't checked, and neither are attributes, which are constants in the assembly's metadata: their arguments where they're used, and what an attribute declares outside its methods' bodies.

| Rule | What it finds |
| --- | --- |
| `DnaGame0001` | A class that isn't static. Attributes are allowed |
| `DnaGame0002` | `object` or `dynamic` |
| `DnaGame0003` | A C# string: its type, a literal, an interpolated string, `nameof`, or what a method or property from another assembly gives |
| `DnaGame0004` | An array: its type, `new T[]`, a collection expression that makes one, or a `params` array |
| `DnaGame0005` | A class or interface from `System.Collections`, such as `List<T>` or `Dictionary<TKey, TValue>`, a collection from `System.Collections.Immutable`, such as `ImmutableArray<T>`, and `StringBuilder`. `EqualityComparer<T>` and `Comparer<T>` are allowed. Use [DNA's collections](../02-making-a-game/05-collections.md) |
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
| `DnaGame0016` | A math function that uses the C library, such as `MathF.Sin`, `Math.Pow` or `float.Atan2` |
| `DnaGame0017` | A vector, quaternion, plane or matrix type from `System.Numerics` |

`DnaGame0012` finds copies of structs larger than 16 bytes, the most that x64 Linux and macOS, and every arm64 platform, pass in registers. A copy is a struct that's already somewhere, such as a local, a parameter or a field, being assigned, passed to a parameter without `ref`, `in` or `ref readonly`, returned, or used in `foreach` without `ref`. Making a struct, with `new` or `default`, isn't a copy. To allow copies of a struct, mark it `[AllowCopy]`, from `bottlenoselabs.Dna.Framework`. For a struct from another assembly, add `[assembly: AllowCopy(typeof(TheStruct))]`.

`DnaGame0013` and `DnaGame0014` go together, for [Zero C#](https://onurgumus.github.io/zero-csharp/), which has no `catch` or `finally`. `IDisposable` exists for `using`, and `using` is a `finally` block. Without exceptions, a `finally` block only runs code at the end of a scope, so write that code where it belongs: before each `return`. What has to be freed has a `Destroy()` method that the game calls.

Games can't use `unsafe` code: `src/cs/build/Game` turns it off. DNA Framework is where pointers are used, and what it offers games is safe to use, such as spans, `ref` returns and ids.

DNA Framework compiles with C# 15's [updated memory safety rules](https://github.com/dotnet/csharplang/blob/main/proposals/unsafe-evolution.md), as Zero C# does, so they need `LangVersion` set to `preview`. Using a pointer is fine, but reading or writing through one needs an `unsafe` block. Keep the block to the lines that need it. A method marked `unsafe` must be called from one too, so mark only what the caller has to get right, such as an operating system function that takes a pointer. An `extern` function is marked `safe` or `unsafe`. `unsafe` on a type does nothing, and it's an error.

`DnaGame0015` finds calls that compile for every struct, but box the ones that don't override `object`'s methods, so they make garbage and are slow. DNA's own structs don't override them. To compare, use `==` or an `Equals` that takes the same type, from `IEquatable<T>`. A struct needs neither if nothing compares it. To hash a key for a map or a set, use [`IHashKey<T>`](../02-making-a-game/05-collections.md#hash-keys).

`DnaGame0016` finds the functions of `Math`, `MathF`, `float`, `double` and `Half` that come from the operating system's C library, such as `Sin`, `Atan2`, `Exp`, `Log` and `Pow`. Their results can differ in the last bit between Windows, macOS, Linux and Zero C#, so a replay can too. Use [`Maths`](../02-making-a-game/04-maths.md) instead.

`DnaGame0017` finds `System.Numerics`' `Vector`, `Vector2`, `Vector3`, `Vector4`, `Quaternion`, `Plane`, `Matrix3x2` and `Matrix4x4`. Zero C# has its own `System.Numerics`, with other formulas, so its results differ from .NET's, and a recording made with one doesn't replay with the other. Use DNA's, from `bottlenoselabs.Dna.Framework`, which have the same names. See [Maths](../02-making-a-game/04-maths.md#vectors-quaternions-and-matrices).

## Entity Rules

DNA Framework's source generator finds the structs that a game uses with its [entities](../02-making-a-game/12-entities.md#components), from the calls that use them. These rules are errors, because the game would fail a check the first time it ran the code.

| Rule | What it finds |
| --- | --- |
| `DnaEntities0001` | A struct used as two of a component, a tag, a relationship and a system, such as one given a value with `Set` in one place and added with `Add<T>()` in another |
| `DnaEntities0002` | A tag or a relationship with fields, which would never be kept, as they have no value |

A struct used through a type parameter, such as `Set(default(T))` in a generic method, isn't checked here: the world checks it when the game runs.

## Readability Rules

These check all of DNA's C#, except generated code.

| Rule | What it finds |
| --- | --- |
| `DnaReadability0001` | 3 or more parameters that aren't each on their own line |
| `DnaReadability0002` | 2 or more properties of a new object that aren't each on their own line |
| `DnaReadability0003` | An object with 2 or more properties that's made inside a call |

`DnaReadability0001` checks methods, constructors, types, delegates, local functions and indexers. Lambdas and calls aren't checked:

```csharp
public static Mesh CreateGrid(
    Vector2 size,
    int columns,
    int rows)
```

`DnaReadability0002` and `DnaReadability0003` check `new` and `with`. One line does one thing: it sets a property, or it makes a call:

```csharp
var gameOptions = new GameOptions
{
    Title = "My game"u8,
    Width = 1280,
    Height = 720
};
return Game.Run<MyGame>(gameOptions);
```

An object with one property can stay on one line and in a call. An object inside another object can stay there, and so can one where no local variable is possible, such as in a field's value or in `base(...)`. Collections, such as `{ 1, 2, 3 }`, aren't checked.

Editors can fix all three. To fix a whole solution at once, do this for each rule:

```bash
dotnet format analyzers src/cs/bottlenoselabs.Dna.slnx --diagnostics DnaReadability0001 --severity warn
```

The fix for `DnaReadability0003` names the variable after its type, so you may want a better name. It leaves an object where it is when moving it could change the order in which code runs.

## Platform Rules

These check all of DNA's C#, except generated code. A file whose name ends with a platform, such as `Terminal.Windows.cs`, holds code for that platform, as [CODE-7](02-handbook.md#code) says. `.Unix.cs` is for Linux and macOS.

| Rule | What it finds |
| --- | --- |
| `DnaPlatform0001` | A method, property or constructor in a platform's file that isn't marked `[SupportedOSPlatform]` for that platform |

Mark the member, or a type around it, with its platform. A `.Unix.cs` file needs both, or only the one that a member is for:

```csharp
[SupportedOSPlatform("linux")]
[SupportedOSPlatform("macos")]
private static nint OpenOnUnix(ReadOnlySpan<byte> path)
```

Then .NET's own `CA1416` checks every call: code for one platform is only called after asking `TargetPlatform` about it, and never from an `else` that stands for the platforms that are left:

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

A test of one platform's code, such as how Windows splits a command line, is marked for that platform too. It still runs on every computer.

## Adding a Rule

A rule that a computer can check is an analyzer, as [META-3](02-handbook.md#about-the-handbook) says. Use the first of these that can check it:

1. An analyzer that's built into .NET. Turn it on in `build/CodeAnalysis/CodeAnalysis.globalconfig`, as a `warning`.
2. Our own, in `production/framework/Dna.Analyzers`: `DnaReadability` and `DnaPlatform` rules for all C# code, and `DnaGame` rules for game code. Add it to `AnalyzerReleases.Unshipped.md` and to this page. `DnaEntities` rules come from DNA Framework's source generator, in `production/framework/Dna.Framework.Generators`, which has its own `AnalyzerReleases.Unshipped.md`.

Never change or reuse the number of a rule that was released, because it's in people's `.editorconfig`.
