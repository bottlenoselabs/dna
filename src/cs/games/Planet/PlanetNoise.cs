// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal static class PlanetNoise
{
    public static float GetValue(Vector3 position, uint seed)
    {
        var floor = new Vector3(MathF.Floor(position.X), MathF.Floor(position.Y), MathF.Floor(position.Z));
        var fraction = position - floor;
        var weight = fraction * fraction * (new Vector3(3) - (2 * fraction));
        var x = (int)floor.X;
        var y = (int)floor.Y;
        var z = (int)floor.Z;
        var near = GetValueInPlane(x, y, z, weight, seed);
        var far = GetValueInPlane(x, y, z + 1, weight, seed);
        return float.Lerp(near, far, weight.Z);
    }

    private static float GetValueInPlane(
        int x,
        int y,
        int z,
        Vector3 weight,
        uint seed)
    {
        var bottom = float.Lerp(GetValueAt(x, y, z, seed), GetValueAt(x + 1, y, z, seed), weight.X);
        var top = float.Lerp(GetValueAt(x, y + 1, z, seed), GetValueAt(x + 1, y + 1, z, seed), weight.X);
        return float.Lerp(bottom, top, weight.Y);
    }

    private static float GetValueAt(
        int x,
        int y,
        int z,
        uint seed)
    {
        var mixed = Mix(Mix(Mix(seed ^ (uint)x) ^ (uint)y) ^ (uint)z);
        return (float)mixed / uint.MaxValue;
    }

    public static float GetFraction(uint value)
    {
        return (value >> 8) / (float)(1 << 24);
    }

    public static uint Mix(uint value)
    {
        var mixed = (value + 0x9E3779B9) * 0x85EBCA6B;
        mixed = (mixed ^ (mixed >> 15)) * 0xC2B2AE35;
        return mixed ^ (mixed >> 13);
    }
}
