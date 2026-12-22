// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct SeededRandom
{
    private uint _state;

    public SeededRandom(uint seed)
    {
        _state = Noise.Mix(seed);
    }

    public float GetBetween(float least, float most)
    {
        _state = Noise.Mix(_state);
        return float.Lerp(least, most, Noise.GetFraction(_state));
    }

    public int GetCount(int least, int most)
    {
        return Math.Min((int)GetBetween(least, most + 1), most);
    }

    public Vector3 GetColorBetween(Vector3 first, Vector3 second)
    {
        return Vector3.Lerp(first, second, GetBetween(0, 1));
    }
}
