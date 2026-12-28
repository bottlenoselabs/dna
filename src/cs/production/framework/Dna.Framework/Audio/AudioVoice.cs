// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct AudioVoice
{
    public const int FadeSampleCount = 240;

    public required ArrayFrozen<short> Samples;
    public required int ChannelCount;
    public required float Volume;
    public int NextSample;
    public int FadedSampleCount;
    public bool IsFading;

    private const float LargestSample = 32_768;

    public readonly bool HasEnded => NextSample == Samples.Count / ChannelCount || FadedSampleCount == FadeSampleCount;

    public void AddTo(Span<float> mix)
    {
        ReadOnlySpan<short> samples = Samples.AsSpan();
        for (var i = 0; i + 1 < mix.Length && !HasEnded; i += AudioMixer.ChannelCount)
        {
            var fade = 1 - ((float)FadedSampleCount / FadeSampleCount);
            var scale = Volume * fade / LargestSample;
            var left = NextSample * ChannelCount;
            var right = left + ChannelCount - 1;
            mix[i] += samples[left] * scale;
            mix[i + 1] += samples[right] * scale;
            NextSample++;
            FadedSampleCount += IsFading ? 1 : 0;
        }
    }
}
