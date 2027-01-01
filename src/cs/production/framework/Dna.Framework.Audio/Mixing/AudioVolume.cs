// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct AudioVolume
{
    private int _percent;
    private float _mixedVolume;

    public AudioVolume(int percent)
    {
        Percent = percent;
        _mixedVolume = GetVolume();
    }

    public int Percent
    {
        get => Volatile.Read(ref _percent);
        set => Volatile.Write(ref _percent, Math.Clamp(value, 0, 100));
    }

    public AudioRamp TakeRamp()
    {
        var start = _mixedVolume;
        _mixedVolume = GetVolume();
        return new AudioRamp(start, _mixedVolume);
    }

    private float GetVolume()
    {
        var share = Percent / 100f;
        return share * share;
    }
}
