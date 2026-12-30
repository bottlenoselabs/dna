// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

public struct Players
{
    public SpriteImage Image;
    public PlayerPlaces IsPlaying;
    public PlayerHealth HealthLost;

    public readonly int Count
    {
        get
        {
            var count = 0;
            foreach (var isPlaying in IsPlaying[..])
            {
                count += isPlaying ? 1 : 0;
            }

            return count;
        }
    }
}
