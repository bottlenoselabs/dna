# Maths

`Maths`, in DNA Framework, has the math functions whose results would otherwise differ between platforms: `Sin`, `Cos`, `SinCos`, `Tan`, `Asin`, `Acos`, `Atan`, `Atan2`, `Exp`, `Log` and `Pow`. They take and return `float`, as `MathF`'s do:

```csharp
var (sine, cosine) = Maths.SinCos(angle);
var heading = Maths.Atan2(direction.Y, direction.X);
```

## Why

`MathF.Sin`, and the other functions of `MathF`, `Math`, `float` and `double` like it, come from the operating system's C library. Windows, macOS and Linux each have their own, and so does Zero C#, and they can differ in the last bit. A game that uses them can play differently on another platform, and a [recording](input.md#recording-and-replaying) made there doesn't replay the same. `DnaGame0016`, one of the [game code rules](rules.md#game-code-rules), finds them.

`Maths` is written in C#. It computes in `double`, with only `+`, `-`, `*`, `/`, `Math.Sqrt`, `Math.Floor` and `Math.Round`, which give the same bits everywhere, and rounds to `float` once at the end. Its results are the same with .NET's JIT, with NativeAOT and with Zero C#, on every operating system and CPU.

## Accuracy

Each function is within one bit of `(float)Math.X((double)x)`, .NET's `double` result rounded to `float`. For every `float`, `Sin`, `Cos`, `Tan`, `Asin`, `Acos` and `Atan` give exactly that, and `Exp` and `Log` give it for all but two inputs each. Large angles are reduced exactly, with 256 bits of 2/pi, so `Sin(1e30f)` is right too. Infinities, NaN and zeros give what `MathF` gives, such as `Atan2(0, -1)` being `MathF.PI` and `Pow(-8, 1f / 3)` being NaN.

The tests in `MathsTests.cs` check the accuracy against `Math`, and a hash of the results on fixed inputs, so a change that alters a result fails on every platform.

## What's still platform dependent

`System.Numerics` calls `MathF` in a few places: `Matrix3x2.CreateRotation`, `Matrix4x4.CreateRotationX`, `Y` and `Z`, `CreateFromAxisAngle`, `CreateFromYawPitchRoll` and `CreatePerspectiveFieldOfView`, and `Quaternion.CreateFromAxisAngle`, `CreateFromYawPitchRoll` and `Slerp`. What they return can differ in the last bit between platforms.
