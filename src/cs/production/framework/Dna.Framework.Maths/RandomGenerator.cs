// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public struct RandomGenerator
{
    private const ulong Step = 0x9E3779B97F4A7C15;
    private const ulong FirstMultiplier = 0xBF58476D1CE4E5B9;
    private const ulong SecondMultiplier = 0x94D049BB133111EB;
    private const int BitsNotInAFraction = 64 - 24;
    private const float LargestFractionPlusOne = 1 << 24;

    private ulong _state;

    public static RandomGenerator Create(ulong seed)
    {
        return new RandomGenerator { _state = seed };
    }

    public static RandomGenerator Create(ulong seed, ulong place)
    {
        return new RandomGenerator { _state = Mix(seed + Step) + place };
    }

    public float GetFraction()
    {
        return (GetBits() >> BitsNotInAFraction) / LargestFractionPlusOne;
    }

    public float GetBetween(float least, float most)
    {
        return least + ((most - least) * GetFraction());
    }

    public int GetCount(int least, int most)
    {
        if (most < least)
        {
            Checks.Fail("RandomGenerator.GetCount needs a most that isn't below its least."u8);
            return least;
        }

        var countOfResults = (ulong)((long)most - least + 1);
        var highBits = GetBits() >> 32;
        return (int)(least + (long)((highBits * countOfResults) >> 32));
    }

    internal ulong GetBits()
    {
        _state += Step;
        return Mix(_state);
    }

    private static ulong Mix(ulong value)
    {
        var mixed = (value ^ (value >> 30)) * FirstMultiplier;
        mixed = (mixed ^ (mixed >> 27)) * SecondMultiplier;
        return mixed ^ (mixed >> 31);
    }
}
