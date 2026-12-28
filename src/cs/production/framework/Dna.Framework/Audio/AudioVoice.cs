// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct AudioVoice
{
    public const int FadeSampleCount = 240;

    public required SoundSamples* Sound;
    public required Vector2 Volume;
    public int NextSample;
    public int FadedSampleCount;
    public bool IsFading;

    private const float LargestSample = 32_768;

    public readonly bool HasEnded
    {
        get
        {
            unsafe
            {
                return NextSample == Sound->Samples.Count / Sound->ChannelCount || FadedSampleCount == FadeSampleCount;
            }
        }
    }

    public void AddTo(Span<float> mix)
    {
        ReadOnlySpan<short> samples;
        int channelCount;
        unsafe
        {
            samples = Sound->Samples.AsSpan();
            channelCount = Sound->ChannelCount;
        }

        for (var i = 0; i + 1 < mix.Length && !HasEnded; i += AudioMixer.ChannelCount)
        {
            var fade = 1 - ((float)FadedSampleCount / FadeSampleCount);
            var scale = Volume * (fade / LargestSample);
            var left = NextSample * channelCount;
            var right = left + channelCount - 1;
            mix[i] += samples[left] * scale.X;
            mix[i + 1] += samples[right] * scale.Y;
            NextSample++;
            FadedSampleCount += IsFading ? 1 : 0;
        }
    }
}
