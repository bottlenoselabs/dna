// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class CharacterClipFunctions
{
    public const int ClipCount = 4;

    public static Result<CharacterClips> Read(in AnimationClips clips)
    {
        var idle = clips.AddFromFile("Characters/Idle.clip2d"u8);
        if (idle.IsError)
        {
            return idle.Error;
        }

        var run = clips.AddFromFile("Characters/Run.clip2d"u8);
        if (run.IsError)
        {
            return run.Error;
        }

        var jump = clips.AddFromFile("Characters/Jump.clip2d"u8);
        if (jump.IsError)
        {
            return jump.Error;
        }

        var fall = clips.AddFromFile("Characters/Fall.clip2d"u8);
        if (fall.IsError)
        {
            return fall.Error;
        }

        return new CharacterClips
        {
            Idle = idle.Value,
            Run = run.Value,
            Jump = jump.Value,
            Fall = fall.Value
        };
    }
}
