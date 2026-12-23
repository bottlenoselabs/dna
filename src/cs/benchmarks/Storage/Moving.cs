// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal static class Moving
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Move(
        Span<Position> positions,
        ReadOnlySpan<Velocity> velocities)
    {
        for (var i = 0; i < positions.Length; i++)
        {
            ref var position = ref positions[i];
            ref readonly var velocity = ref velocities[i];
            position.X += velocity.X;
            position.Y += velocity.Y;
            position.Z += velocity.Z;
        }
    }
}
