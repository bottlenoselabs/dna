// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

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
                TrialStepping.StepTwelve(
                    Get<byte>(table),
                    Get<sbyte>(table),
                    Get<short>(table),
                    Get<ushort>(table),
                    Get<int>(table),
                    Get<uint>(table),
                    Get<long>(table),
                    Get<ulong>(table),
                    Get<char>(table),
                    Get<float>(table),
                    Get<double>(table),
                    Get<nint>(table));
                last = Get<nint>(table)[^1];
            }
        }

        return (ulong)last;
    }

    public readonly void Finish()
    {
        _world.Destroy();
    }

    private static Span<float> Get<T>(EntityTable table)
        where T : unmanaged
    {
        return MemoryMarshal.Cast<TrialColumn<T>, float>(table.GetSpan<TrialColumn<T>>());
    }
}
