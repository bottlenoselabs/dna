# Maths

`Maths`, in DNA Framework, has the math functions whose results would otherwise differ between platforms: `Sin`, `Cos`, `SinCos`, `Tan`, `Asin`, `Acos`, `Atan`, `Atan2`, `Exp`, `Log` and `Pow`. DNA Framework also has [vectors, quaternions and matrices](#vectors-quaternions-and-matrices) that give the same results everywhere. The functions take and return `float`, as `MathF`'s do:

```csharp
var (sine, cosine) = Maths.SinCos(angle);
var heading = Maths.Atan2(direction.Y, direction.X);
```

## Why

`MathF.Sin`, and the other functions of `MathF`, `Math`, `float` and `double` like it, come from the operating system's C library. Windows, macOS and Linux each have their own, and so does Zero C#, and they can differ in the last bit. A game that uses them can play differently on another platform, and a [recording](02-input.md#recording-and-replaying) made there doesn't replay the same. `DnaGame0016`, one of the [game code rules](../03-working-on-dna/01-compiler-rules.md#game-code-rules), finds them.

`Maths` is written in C#. It computes in `double`, with only `+`, `-`, `*`, `/`, `Math.Sqrt`, `Math.Floor` and `Math.Round`, which give the same bits everywhere, and rounds to `float` once at the end. Its results are the same with .NET's JIT, with NativeAOT and with Zero C#, on every operating system and CPU.

## Accuracy

Each function is within one bit of `(float)Math.X((double)x)`, .NET's `double` result rounded to `float`. For every `float`, `Sin`, `Cos`, `Tan`, `Asin`, `Acos` and `Atan` give exactly that, and `Exp` and `Log` give it for all but two inputs each. Large angles are reduced exactly, with 256 bits of 2/pi, so `Sin(1e30f)` is right too. Infinities, NaN and zeros give what `MathF` gives, such as `Atan2(0, -1)` being `MathF.PI` and `Pow(-8, 1f / 3)` being NaN.

The tests in `MathsTests.cs` check the accuracy against `Math`, and a hash of the results on fixed inputs, so a change that alters a result fails on every platform.

## Vectors, quaternions and matrices

DNA Framework has its own `Vector2`, `Vector3`, `Vector4`, `Quaternion`, `Matrix3x2` and `Matrix4x4`, with the names, fields and functions of `System.Numerics`'. Games use them the same way:

```csharp
var rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn);
var forward = Vector3.Transform(-Vector3.UnitZ, rotation);
var cameraToScreen = Matrix4x4.CreatePerspectiveFieldOfView(fieldOfView, aspectRatio, nearDistance, farDistance);
```

`System.Numerics` gives different results with .NET and with Zero C#, which has its own version, written with other formulas. Its rotations call `MathF`, and much of the rest uses `MultiplyAddEstimate`, which is fused on some CPUs and not on others. So a recording made with .NET didn't replay with Zero C#. DNA's types compute each result with the same operations in the same order, never fused, and call `Maths` for sines and cosines. Their results are the same with .NET's JIT, with NativeAOT and with Zero C#, on every platform. `DnaGame0017`, one of the [game code rules](../03-working-on-dna/01-compiler-rules.md#game-code-rules), finds uses of `System.Numerics`' types.

With Zero C#, which games are published with, they're as fast as `System.Numerics`, or faster:

- They're structs of `float` fields, laid out as `System.Numerics`' are, so a `Matrix4x4` goes in [GPU arguments](08-gpu.md) as it is.
- A matrix product, and a vector transformed by a matrix, load each row as a `Vector128<float>`. Zero C# compiles `Vector128` to SIMD too.
- A `Vector4` or a `Quaternion` is added, subtracted and scaled as a `Vector128<float>`, which it's cast to and from without going through memory.
- What rearranges components, such as a cross product or a quaternion product, is plain `float` arithmetic, inlined. Zero C# reads a `Vector128`'s components one by one slowly, so with `Vector128` these were slower there, though faster with .NET.
- Matrices are passed with `in`, so they aren't copied.

`benchmarks/Maths` times them against `System.Numerics`, and hashes the results, which are the same in each build for DNA's types. Run it with `dotnet run --project src/cs/benchmarks/Maths -c Release -p:GpuApi=None`, and add `-p:IsZeroCSharp=true` for Zero C#. On a Windows x64 PC, in nanoseconds:

| Operation | `System.Numerics`, .NET / NativeAOT / Zero C# | DNA, .NET / NativeAOT / Zero C# |
| --- | --- | --- |
| `Vector3.Transform` with a `Quaternion` | 4.6 / 4.6 / 7.4 | 3.5 / 3.5 / 3.8 |
| `Vector4.Transform` with a `Matrix4x4` | 2.8 / 2.7 / 8.3 | 2.8 / 2.6 / 2.8 |
| `Quaternion` product | 2.7 / 2.8 / 6.1 | 3.2 / 3.2 / 4.0 |
| `Matrix4x4` product | 5.1 / 5.1 / 42 | 3.9 / 4.0 / 5.0 |

On a Mac with an Apple M4, in nanoseconds:

| Operation | `System.Numerics`, .NET / NativeAOT / Zero C# | DNA, .NET / NativeAOT / Zero C# |
| --- | --- | --- |
| `Vector3.Transform` with a `Quaternion` | 2.1 / 2.2 / 2.8 | 2.1 / 2.1 / 2.1 |
| `Vector4.Transform` with a `Matrix4x4` | 1.0 / 1.0 / 2.7 | 0.94 / 0.95 / 0.84 |
| `Quaternion` product | 1.0 / 1.0 / 2.0 | 1.8 / 1.8 / 1.8 |
| `Matrix4x4` product | 3.0 / 3.0 / 14 | 3.0 / 3.0 / 3.0 |

Their results are within a few millionths of what .NET's `System.Numerics` gives, but not always the same bits. `Matrix3x2.CreateRotation` is more accurate for large angles than `System.Numerics`', and doesn't round angles near a quarter turn to exactly 0 or 1. `Matrix4x4.CreatePerspectiveFieldOfView` ends the game, with a [log](07-logging.md) message, when it's given a field of view outside 0 to pi, or distances that aren't 0 < near < far. `Matrix4x4.Invert` and `Matrix3x2.Invert` return `false`, and a matrix of NaN, for a matrix that can't be inverted. Matrices aren't `IEquatable<T>`, to be passed with `in`: compare them with `==`.

The tests in `MathsTypesTests.cs` compare them with `System.Numerics`, check their layout, and hash their results.
