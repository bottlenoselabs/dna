// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct Sounds
{
    public Sound Shot { get; private set; }

    public Sound Hit { get; private set; }

    public Sound WallHit { get; private set; }

    public Sound Jump { get; private set; }

    public static bool TryRead(out Sounds sounds)
    {
        var isRead = true;
        isRead &= TryRead("sounds/shot.sound"u8, out var shot);
        isRead &= TryRead("sounds/hit.sound"u8, out var hit);
        isRead &= TryRead("sounds/wall.sound"u8, out var wallHit);
        isRead &= TryRead("sounds/jump.sound"u8, out var jump);
        sounds = new Sounds
        {
            Shot = shot,
            Hit = hit,
            WallHit = wallHit,
            Jump = jump
        };
        if (!isRead)
        {
            sounds.Destroy();
        }

        return isRead;
    }

    public void Destroy()
    {
        Shot.Destroy();
        Hit.Destroy();
        WallHit.Destroy();
        Jump.Destroy();
    }

    private static bool TryRead(ReadOnlySpan<byte> path, out Sound sound)
    {
        var read = Sound.ReadFromFile(path);
        if (read.TryGetValue(out sound))
        {
            return true;
        }

        Log.Error("The sound '{0}' couldn't be read: {1}"u8, path, read.Error);
        return false;
    }
}
