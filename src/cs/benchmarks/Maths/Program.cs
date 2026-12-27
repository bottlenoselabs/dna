// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;
using Numerics = System.Numerics;

const int Count = 256;
const int Repeats = 40000;
const int Rounds = 3;

Span<Vector3> vectors = stackalloc Vector3[Count];
Span<Vector4> vectors4 = stackalloc Vector4[Count];
Span<Quaternion> rotations = stackalloc Quaternion[Count];
Span<Matrix4x4> matrices = stackalloc Matrix4x4[Count];
var state = 12345UL;
for (var i = 0; i < Count; i++)
{
    vectors[i] = new Vector3(Next(ref state), Next(ref state), Next(ref state));
    vectors4[i] = new Vector4(Next(ref state), Next(ref state), Next(ref state), Next(ref state));
    rotations[i] = Quaternion.Normalize(new Quaternion(Next(ref state), Next(ref state), Next(ref state), Next(ref state)));
    matrices[i] = new Matrix4x4(
        Next(ref state),
        Next(ref state),
        Next(ref state),
        Next(ref state),
        Next(ref state),
        Next(ref state),
        Next(ref state),
        Next(ref state),
        Next(ref state),
        Next(ref state),
        Next(ref state),
        Next(ref state),
        Next(ref state),
        Next(ref state),
        Next(ref state),
        Next(ref state));
}

var numericsVectors = Cast<Vector3, Numerics.Vector3>(vectors);
var numericsVectors4 = Cast<Vector4, Numerics.Vector4>(vectors4);
var numericsRotations = Cast<Quaternion, Numerics.Quaternion>(rotations);
var numericsMatrices = Cast<Matrix4x4, Numerics.Matrix4x4>(matrices);

for (var round = 0; round < Rounds; round++)
{
    var isLast = round == Rounds - 1;

    var start = Stopwatch.GetTimestamp();
    var numericsVectorSum = Numerics.Vector3.Zero;
    for (var repeat = 0; repeat < Repeats; repeat++)
    {
        for (var i = 0; i < Count; i++)
        {
            numericsVectorSum += Numerics.Vector3.Transform(numericsVectors[i], numericsRotations[(i + repeat) % Count]);
        }
    }

    Report(isLast, "Vector3.Transform with a Quaternion, System.Numerics"u8, start, numericsVectorSum);
    start = Stopwatch.GetTimestamp();
    var vectorSum = Vector3.Zero;
    for (var repeat = 0; repeat < Repeats; repeat++)
    {
        for (var i = 0; i < Count; i++)
        {
            vectorSum += Vector3.Transform(vectors[i], rotations[(i + repeat) % Count]);
        }
    }

    Report(isLast, "Vector3.Transform with a Quaternion, DNA"u8, start, vectorSum);

    start = Stopwatch.GetTimestamp();
    var numericsVector4Sum = Numerics.Vector4.Zero;
    for (var repeat = 0; repeat < Repeats; repeat++)
    {
        for (var i = 0; i < Count; i++)
        {
            numericsVector4Sum += Numerics.Vector4.Transform(numericsVectors4[i], numericsMatrices[(i + repeat) % Count]);
        }
    }

    Report(isLast, "Vector4.Transform with a Matrix4x4, System.Numerics"u8, start, numericsVector4Sum);
    start = Stopwatch.GetTimestamp();
    var vector4Sum = Vector4.Zero;
    for (var repeat = 0; repeat < Repeats; repeat++)
    {
        for (var i = 0; i < Count; i++)
        {
            vector4Sum += Vector4.Transform(vectors4[i], matrices[(i + repeat) % Count]);
        }
    }

    Report(isLast, "Vector4.Transform with a Matrix4x4, DNA"u8, start, vector4Sum);

    start = Stopwatch.GetTimestamp();
    var numericsRotationSum = Numerics.Quaternion.Zero;
    for (var repeat = 0; repeat < Repeats; repeat++)
    {
        for (var i = 0; i < Count; i++)
        {
            numericsRotationSum += numericsRotations[i] * numericsRotations[(i + repeat) % Count];
        }
    }

    Report(isLast, "Quaternion product, System.Numerics"u8, start, numericsRotationSum);
    start = Stopwatch.GetTimestamp();
    var rotationSum = Quaternion.Zero;
    for (var repeat = 0; repeat < Repeats; repeat++)
    {
        for (var i = 0; i < Count; i++)
        {
            rotationSum += rotations[i] * rotations[(i + repeat) % Count];
        }
    }

    Report(isLast, "Quaternion product, DNA"u8, start, rotationSum);

    start = Stopwatch.GetTimestamp();
    var numericsMatrixSum = default(Numerics.Matrix4x4);
    for (var repeat = 0; repeat < Repeats; repeat++)
    {
        for (var i = 0; i < Count; i++)
        {
            numericsMatrixSum += numericsMatrices[i] * numericsMatrices[(i + repeat) % Count];
        }
    }

    Report(isLast, "Matrix4x4 product, System.Numerics"u8, start, numericsMatrixSum);
    start = Stopwatch.GetTimestamp();
    var matrixSum = default(Matrix4x4);
    for (var repeat = 0; repeat < Repeats; repeat++)
    {
        for (var i = 0; i < Count; i++)
        {
            matrixSum += matrices[i] * matrices[(i + repeat) % Count];
        }
    }

    Report(isLast, "Matrix4x4 product, DNA"u8, start, matrixSum);
}

return 0;

static float Next(ref ulong state)
{
    state = (state * 6364136223846793005UL) + 1442695040888963407UL;
    return ((state >> 40) / (float)(1 << 24) * 2) - 1;
}

static Span<TTo> Cast<TFrom, TTo>(Span<TFrom> values)
    where TFrom : unmanaged
    where TTo : unmanaged
{
    var result = new TTo[values.Length];
    MemoryMarshal.Cast<TFrom, TTo>(values).CopyTo(result);
    return result;
}

static void Report<T>(
    bool isLast,
    ReadOnlySpan<byte> name,
    long start,
    T sum)
    where T : unmanaged
{
    if (!isLast)
    {
        return;
    }

    var nanoseconds = (Stopwatch.GetTimestamp() - start) * 1e9 / Stopwatch.Frequency / ((double)Count * Repeats);
    var hash = 14695981039346656037UL;
    var components = MemoryMarshal.Cast<T, float>(MemoryMarshal.CreateSpan(ref sum, 1));
    foreach (var component in components)
    {
        hash = (hash ^ (ulong)BitConverter.SingleToInt32Bits(component)) * 1099511628211UL;
    }

    Log.Info("{0}: {1} ns, hash {2}"u8, name, Math.Round(nanoseconds, 2), (long)(hash % 1000000007));
}
