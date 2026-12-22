// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal struct ParticleRandom
{
    private const uint Seed = 0x9E3779B9;
    private const int FirstShift = 13;
    private const int SecondShift = 17;
    private const int ThirdShift = 5;
    private const int BitsNotUsed = 8;
    private const float LargestPlusOne = 1 << 24;

    private uint _state;

    public static ParticleRandom Create()
    {
        return new ParticleRandom { _state = Seed };
    }

    public float GetBetween(float least, float most)
    {
        _state ^= _state << FirstShift;
        _state ^= _state >> SecondShift;
        _state ^= _state << ThirdShift;
        var share = (_state >> BitsNotUsed) / LargestPlusOne;
        return least + ((most - least) * share);
    }
}
