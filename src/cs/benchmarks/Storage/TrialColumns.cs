// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal struct TrialColumns(int entityCount, int repeatCount) : IBenchmark
{
    private World _world;

    public void Prepare()
    {
        _world = World.Create("Benchmark"u8);
        var kind = default(EntityKind)
            .With<TrialColumn<byte>>()
            .With<TrialColumn<sbyte>>()
            .With<TrialColumn<short>>()
            .With<TrialColumn<ushort>>()
            .With<TrialColumn<int>>()
            .With<TrialColumn<uint>>()
            .With<TrialColumn<long>>()
            .With<TrialColumn<ulong>>()
            .With<TrialColumn<char>>()
            .With<TrialColumn<float>>()
            .With<TrialColumn<double>>()
            .With<TrialColumn<nint>>();
        for (var i = 0; i < entityCount; i++)
        {
            _ = _world.CreateEntity(kind);
        }

        _ = Run();
    }

    public readonly ulong Run()
    {
        var last = 0F;
        for (var repeat = 0; repeat < repeatCount; repeat++)
        {
            foreach (var table in _world.Query<TrialColumn<byte>>())
            {
                StepTwelve(
                    table.GetSpan<TrialColumn<byte>>(),
                    table.GetSpan<TrialColumn<sbyte>>(),
                    table.GetSpan<TrialColumn<short>>(),
                    table.GetSpan<TrialColumn<ushort>>(),
                    table.GetSpan<TrialColumn<int>>(),
                    table.GetSpan<TrialColumn<uint>>(),
                    table.GetSpan<TrialColumn<long>>(),
                    table.GetSpan<TrialColumn<ulong>>(),
                    table.GetSpan<TrialColumn<char>>(),
                    table.GetSpan<TrialColumn<float>>(),
                    table.GetSpan<TrialColumn<double>>(),
                    table.GetSpan<TrialColumn<nint>>());
                last = table.GetSpan<TrialColumn<nint>>()[^1].Value;
            }
        }

        return (ulong)last;
    }

    public readonly void Finish()
    {
        _world.Destroy();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void StepTwelve(
        Span<TrialColumn<byte>> a,
        Span<TrialColumn<sbyte>> b,
        Span<TrialColumn<short>> c,
        Span<TrialColumn<ushort>> d,
        Span<TrialColumn<int>> e,
        Span<TrialColumn<uint>> f,
        Span<TrialColumn<long>> g,
        Span<TrialColumn<ulong>> h,
        Span<TrialColumn<char>> k,
        Span<TrialColumn<float>> l,
        Span<TrialColumn<double>> m,
        Span<TrialColumn<nint>> n)
    {
        for (var i = 0; i < a.Length; i++)
        {
            Step(ref a[i]);
            Step(ref b[i]);
            Step(ref c[i]);
            Step(ref d[i]);
            Step(ref e[i]);
            Step(ref f[i]);
            Step(ref g[i]);
            Step(ref h[i]);
            Step(ref k[i]);
            Step(ref l[i]);
            Step(ref m[i]);
            Step(ref n[i]);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Step<T>(ref TrialColumn<T> column)
        where T : unmanaged
    {
        column.Value += 1;
    }
}
