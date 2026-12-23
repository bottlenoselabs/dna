// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal struct PlainLooping(int entityCount, int repeatCount) : IBenchmark
{
    private ArrayFixed<Position> _positions;
    private ArrayFixed<Velocity> _velocities;

    public void Prepare()
    {
        _positions = ArrayFixed.Create<Position>(Memory.Allocator, entityCount);
        _velocities = ArrayFixed.Create<Velocity>(Memory.Allocator, entityCount);
        for (var i = 0; i < entityCount; i++)
        {
            _ = _positions.Add(new Position { X = i });
            _ = _velocities.Add(new Velocity { X = 1 });
        }
    }

    public readonly ulong Run()
    {
        for (var repeat = 0; repeat < repeatCount; repeat++)
        {
            Moving.Move(_positions.AsSpan(), _velocities.AsSpan());
        }

        return (ulong)_positions[entityCount - 1].X;
    }

    public readonly void Finish()
    {
        _positions.Destroy();
        _velocities.Destroy();
    }
}
