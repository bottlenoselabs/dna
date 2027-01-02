// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Assetyard;

internal static class SoundMaker
{
    private const uint NoiseSeed = 0x9E3779B9;

    public static bool TryMake(
        List<SoundLayer> layers,
        out RawSound sound,
        out string problem)
    {
        return TryConvert(
            Mix(layers),
            "layers",
            out sound,
            out problem);
    }

    public static float[] Mix(List<SoundLayer> layers)
    {
        var sampleCount = layers.Max(static layer => CountSamples(layer.DelaySeconds) + CountSamples(layer.Seconds));
        var mix = new float[sampleCount];
        for (var index = 0; index < layers.Count; index++)
        {
            Add(layers[index], NoiseSeed + (uint)index, mix);
        }

        return mix;
    }

    public static bool TryConvert(
        float[] mix,
        string parts,
        out RawSound sound,
        out string problem)
    {
        var loudest = mix.Max(MathF.Abs);
        if (loudest > 1)
        {
            sound = default;
            problem = $"is {loudest:0.00} at its loudest, and 1 is the most: turn its {parts}' volumes down";
            return false;
        }

        var samples = new byte[mix.Length * WavReader.BytesPerSample];
        for (var index = 0; index < mix.Length; index++)
        {
            var sample = (short)MathF.Round(mix[index] * short.MaxValue);
            BinaryPrimitives.WriteInt16LittleEndian(samples.AsSpan(index * WavReader.BytesPerSample), sample);
        }

        problem = string.Empty;
        sound = new RawSound
        {
            ChannelCount = 1,
            Samples = samples
        };
        return true;
    }

    private static int CountSamples(float seconds)
    {
        return (int)MathF.Ceiling(seconds * WavReader.SamplesPerSecond);
    }

    private static void Add(
        in SoundLayer layer,
        uint noise,
        float[] mix)
    {
        var first = CountSamples(layer.DelaySeconds);
        var count = CountSamples(layer.Seconds);
        var fadeInCount = CountSamples(layer.FadeInSeconds);
        var hertz = (double)layer.StartHertz;
        var hertzChange = Math.Pow(layer.EndHertz / hertz, 1.0 / count);
        var cycle = 0.0;
        var filtered = 0.0;
        for (var index = 0; index < count; index++)
        {
            double sample;
            if (layer.Wave == SoundWave.Noise)
            {
                var share = 1 - Math.Exp(-Math.Tau * hertz / WavReader.SamplesPerSecond);
                filtered += share * (NextNoise(ref noise) - filtered);
                sample = filtered;
            }
            else
            {
                sample = GetWave(layer.Wave, cycle);
            }

            var fadeIn = index < fadeInCount ? (double)index / fadeInCount : 1;
            var left = 1 - ((double)index / count);
            mix[first + index] += (float)(sample * fadeIn * left * left * layer.Volume);
            cycle = (cycle + (hertz / WavReader.SamplesPerSecond)) % 1;
            hertz *= hertzChange;
        }
    }

    private static double GetWave(SoundWave wave, double cycle)
    {
        return wave switch
        {
            SoundWave.Sine => Math.Sin(Math.Tau * cycle),
            SoundWave.Triangle => 1 - (4 * Math.Abs(((cycle + 0.25) % 1) - 0.5)),
            SoundWave.Square => cycle < 0.5 ? 1 : -1,
            _ => (2 * ((cycle + 0.5) % 1)) - 1
        };
    }

    private static double NextNoise(ref uint noise)
    {
        noise ^= noise << 13;
        noise ^= noise >> 17;
        noise ^= noise << 5;
        return (2.0 * noise / uint.MaxValue) - 1;
    }
}
