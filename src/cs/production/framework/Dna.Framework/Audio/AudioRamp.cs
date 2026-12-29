// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct AudioRamp
{
    private readonly float _start;
    private readonly float _end;

    public AudioRamp(float start, float end)
    {
        _start = start;
        _end = end;
    }

    public float GetVolume(int index, int length)
    {
        var share = (float)(index + AudioMixer.ChannelCount) / length;
        return _start + ((_end - _start) * share);
    }

    public void Apply(Span<float> mix)
    {
        for (var i = 0; i + 1 < mix.Length; i += AudioMixer.ChannelCount)
        {
            var volume = GetVolume(i, mix.Length);
            mix[i] *= volume;
            mix[i + 1] *= volume;
        }
    }
}
