// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
[NotState]
[UsesOnlyArguments]
public struct SoundQueue
{
    public const int Capacity = AudioMixer.MaximumPlayingCount;

    private ArrayBoundedInline<SoundPlay, SoundPlays> _plays;

    public void Play(Sound sound, float volume = 1)
    {
        Play(sound, new Vector2(volume));
    }

    public void Play(Sound sound, Vector2 leftAndRightVolume)
    {
        if (leftAndRightVolume == Vector2.Zero)
        {
            return;
        }

        ref var plays = ref _plays;
        foreach (ref var queued in plays)
        {
            if (queued.Sound.Handle == sound.Handle)
            {
                queued.Volume = Vector2.Max(queued.Volume, leftAndRightVolume);
                return;
            }
        }

        if (plays.Count < plays.Capacity)
        {
            var play = new SoundPlay
            {
                Sound = sound,
                Volume = leftAndRightVolume
            };
            _ = plays.Add(play);
        }
    }

    internal bool TryTake(out SoundPlay play)
    {
        ref var plays = ref _plays;
        if (plays.Count == 0)
        {
            play = default;
            return false;
        }

        play = plays[plays.Count - 1];
        plays.RemoveAt(plays.Count - 1);
        return true;
    }
}
