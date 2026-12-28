// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct AudioLimiter
{
    private const float RecoverySeconds = 0.2f;
    private const float RecoveryPerSample = 1 / (RecoverySeconds * AudioMixer.SamplesPerSecond);

    private float _reduction;

    public void Limit(Span<float> mix)
    {
        for (var i = 0; i + 1 < mix.Length; i += AudioMixer.ChannelCount)
        {
            ref var left = ref mix[i];
            ref var right = ref mix[i + 1];
            var peak = Math.Max(Math.Abs(left), Math.Abs(right));
            var neededReduction = peak > 1 ? 1 - (1 / peak) : 0;
            _reduction = Math.Max(neededReduction, _reduction - RecoveryPerSample);
            var scale = 1 - _reduction;
            left = Math.Clamp(left * scale, -1, 1);
            right = Math.Clamp(right * scale, -1, 1);
        }
    }
}
