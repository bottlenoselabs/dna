# Maths

`Maths`, in DNA Framework, has the math functions whose results would otherwise differ between platforms: `Sin`, `Cos`, `SinCos`, `Tan`, `Asin`, `Acos`, `Atan`, `Atan2`, `Exp`, `Log`, `Pow` and `Lerp`. DNA Framework also has [vectors, quaternions and matrices](#vectors-quaternions-and-matrices) that give the same results everywhere. The functions take and return `float`, as `MathF`'s do:

```csharp
var (sine, cosine) = Maths.SinCos(angle);
var heading = Maths.Atan2(direction.Y, direction.X);
```

- **`MathF.Sin`,** and the other functions of `MathF`, `Math`, `float` and `double` like it, can give different results on different computers, and with Zero C#.
- **A game that uses them** can play differently on another platform, and a [recording](02-input.md#recording-and-replaying) made there doesn't replay the same.
- **`DnaGame0016`,** one of the [game code rules](../03-working-on-dna/03-compiler-rules.md#game-code-rules), finds them.

Each function but `Lerp` is within one bit of `(float)Math.X((double)x)`, .NET's `double` result rounded to `float`, and gives what `MathF` gives for infinities, NaN and zeros.

`Maths.MaxBranchless` does what `Math.Max` does, for systems that run on many entities:

- **Use it only where the CPU [can't guess](../04-optimizing-your-game/01-performance.md#not-making-the-cpu-guess)** which value is larger.
- **With NaN or two zeros,** it gives the second value.

## Random numbers

`RandomGenerator` makes the same numbers from the same seed, on every platform:

```csharp
var random = RandomGenerator.Create(seed);
var seconds = random.GetBetween(2, 5);
var count = random.GetCount(1, 6);
```

- **`GetFraction`** is from 0 to less than 1, **`GetBetween`** is a `float` between two, and **`GetCount`** is an `int` between two, or one of them.
- **Keep it in a component or a singleton,** and take it with `ref`: a copy makes the same numbers again.
- **`RandomGenerator.Create(seed, place)`** is for a parallel system, which can't share one: give it the entity's own seed, and what changes for that entity as the place, such as the day.

## Vectors, quaternions and matrices

DNA Framework has its own `Vector2`, `Vector3`, `Vector4`, `Quaternion`, `Matrix3x2` and `Matrix4x4`, with the names, fields and functions of `System.Numerics`'. Games use them the same way:

```csharp
var rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn);
var forward = Vector3.Transform(-Vector3.UnitZ, rotation);
var cameraToScreen = Matrix4x4.CreatePerspectiveFieldOfView(fieldOfView, aspectRatio, farDistance, nearDistance);
```

- **The axes are right-handed.** X is right, Y is up, and a camera looks along -Z.
- **Matrices multiply in the order they're used:** `modelToWorld * worldToCamera`. Quaternions multiply the other way: `second * first`.
- **The far distance goes first** for [reversed depth](08-gpu.md#depth), where near is 1 and far is 0. With the near distance first, near is 0 and far is 1.

`System.Numerics` gives different results with .NET and with Zero C#. DNA's types give the same with both, on every platform. `DnaGame0017`, one of the [game code rules](../03-working-on-dna/03-compiler-rules.md#game-code-rules), finds uses of `System.Numerics`' types.

Where they differ from `System.Numerics`':

- Their results are within a few millionths of what .NET's `System.Numerics` gives, but not always the same bits.
- `Matrix4x4.CreatePerspectiveFieldOfView` ends the game, with a [log](07-logging.md) message, when it's given a field of view outside 0 to pi, or distances that are the same or aren't above 0. The two can be swapped, but only the last one can be infinite.
- `Matrix4x4.Invert` and `Matrix3x2.Invert` return `false`, and a matrix of NaN, for a matrix that can't be inverted.
- Matrices are passed with `in`, and aren't `IEquatable<T>`: compare them with `==`.

They're laid out as `System.Numerics`' are, so a `Matrix4x4` goes in [GPU arguments](08-gpu.md) as it is.

With Zero C#, which games are built with, they're as fast as `System.Numerics`, or faster. `benchmarks/Maths` times the two. Run it with `dotnet run --project src/cs/benchmarks/Maths -c Release`, and add `-p:IsZeroCSharp=false` for .NET.

## Rays

A `Ray` finds what's at a place on the image, such as under the mouse:

```csharp
var ray = Ray.CreateFromImage(mousePosition / imageSize, worldToCamera * cameraToScreen);
if (ray.TryHit(new Sphere(center, radius), out var distance))
{
    var place = ray.GetPoint(distance);
}
```

- **A place on the image** goes from 0, 0 at the top left to 1, 1 at the bottom right.
- **The matrix has a perspective,** as a camera's does. The ray is most precise when the far distance goes first.
- **`TryHit` gives the distance to where the ray first meets the sphere,** or 0 when it starts inside.
