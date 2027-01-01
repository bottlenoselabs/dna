// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct MultiplayerHeardSounds
{
    public const int Capacity = 256;
    public const int MostStepsApart = 7;

    private const long NoStep = -1;

    private ArrayBounded<MultiplayerHeardSound> _heard;
    private ArrayBounded<MultiplayerPlayedSound> _played;

    public static MultiplayerHeardSounds Create()
    {
        return new MultiplayerHeardSounds
        {
            _heard = ArrayBounded.Create<MultiplayerHeardSound>(Memory.Allocator, Capacity),
            _played = ArrayBounded.Create<MultiplayerPlayedSound>(Memory.Allocator, Capacity)
        };
    }

    public readonly void Clear()
    {
        _heard.Clear();
        _played.Clear();
    }

    public readonly void GoBack(long step)
    {
        for (var i = _heard.Count - 1; i >= 0; i--)
        {
            ref var heard = ref _heard[i];
            if (heard.Step < step - MostStepsApart)
            {
                _heard.RemoveAt(i);
            }
            else if (heard.MatchedStep > step)
            {
                heard.MatchedStep = NoStep;
            }
        }
    }

    public readonly void Add(
        in SoundPlay play,
        long step,
        bool canBeHeard)
    {
        if (_played.Count == Capacity)
        {
            return;
        }

        var played = new MultiplayerPlayedSound
        {
            Play = play,
            Step = step,
            CanBeHeard = canBeHeard
        };
        _ = _played.Add(played);
    }

    public readonly void TakeNew(ref SoundQueue sounds)
    {
        for (var stepsApart = 0; stepsApart <= MostStepsApart; stepsApart++)
        {
            RemoveMatched(stepsApart);
        }

        foreach (ref readonly var played in _played.AsSpan())
        {
            if (!played.CanBeHeard || _heard.Count == Capacity)
            {
                continue;
            }

            sounds.Play(played.Play.Sound, played.Play.Volume);
            var heard = new MultiplayerHeardSound
            {
                Sound = played.Play.Sound,
                Step = played.Step,
                MatchedStep = played.Step
            };
            _ = _heard.Add(heard);
        }

        _played.Clear();
    }

    public void Destroy()
    {
        _heard.Destroy();
        _played.Destroy();
        this = default;
    }

    private readonly void RemoveMatched(int stepsApart)
    {
        for (var i = _played.Count - 1; i >= 0; i--)
        {
            if (TryMatch(_played[i], stepsApart))
            {
                _played.RemoveAt(i);
            }
        }
    }

    private readonly bool TryMatch(in MultiplayerPlayedSound played, int stepsApart)
    {
        foreach (ref var heard in _heard.AsSpan())
        {
            var isMatch = heard.MatchedStep == NoStep && heard.Sound.Handle == played.Play.Sound.Handle;
            if (isMatch && Math.Abs(heard.Step - played.Step) == stepsApart)
            {
                heard.MatchedStep = played.Step;
                return true;
            }
        }

        return false;
    }
}
