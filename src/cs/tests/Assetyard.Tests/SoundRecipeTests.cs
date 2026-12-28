// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Assetyard.Tests;

public sealed class SoundRecipeTests
{
    private const int SamplesPerSecond = WavReader.SamplesPerSecond;

    [Fact]
    public void WhenASineIsMade_ThenItCrossesZeroTwiceForEachCycle()
    {
        var samples = Make(Layer("sine", "\"startHertz\": 440, \"seconds\": 1, \"volume\": 1"));

        Assert.Equal(SamplesPerSecond, samples.Length);
        Assert.InRange(CountCrossings(samples), 870, 880);
    }

    [Theory]
    [InlineData("sine")]
    [InlineData("triangle")]
    [InlineData("square")]
    [InlineData("saw")]
    [InlineData("noise")]
    public void WhenAWaveIsMade_ThenItStartsAndEndsSilentAndStaysUnderItsVolume(string wave)
    {
        var samples = Make(Layer(wave, "\"startHertz\": 1000, \"seconds\": 0.1, \"volume\": 0.5"));

        Assert.Equal(0, samples[0]);
        Assert.InRange(Math.Abs((int)samples[^1]), 0, 10);
        Assert.InRange(samples.Max(static sample => Math.Abs((int)sample)), 1_000, short.MaxValue / 2);
    }

    [Fact]
    public void WhenAPitchFalls_ThenItsEndHasFewerCyclesThanItsStart()
    {
        var samples = Make(Layer("sine", "\"startHertz\": 2000, \"endHertz\": 200, \"seconds\": 0.4, \"volume\": 1"));

        var first = CountCrossings(samples.AsSpan(0, samples.Length / 2));
        var second = CountCrossings(samples.AsSpan(samples.Length / 2));
        Assert.InRange((float)first / second, 2.9f, 3.4f);
    }

    [Fact]
    public void WhenALayerIsDelayed_ThenItIsSilentUntilThen()
    {
        var samples = Make(Layer("square", "\"startHertz\": 1000, \"delaySeconds\": 0.1, \"seconds\": 0.1, \"volume\": 0.5"));

        var delayCount = SamplesPerSecond / 10;
        Assert.InRange(samples.Length, 2 * delayCount, (2 * delayCount) + 2);
        Assert.All(samples[..delayCount], static sample => Assert.Equal(0, sample));
        Assert.Contains(samples[delayCount..], static sample => sample != 0);
    }

    [Fact]
    public void WhenARecipeIsMadeTwice_ThenItsNoiseIsTheSame()
    {
        var recipe = Layer("noise", "\"startHertz\": 4000, \"seconds\": 0.05, \"volume\": 0.5");

        Assert.Equal(Make(recipe), Make(recipe));
    }

    [Fact]
    public void WhenTwoLayersAreNoise_ThenEachHasItsOwn()
    {
        const string Noise = "{ \"wave\": \"noise\", \"startHertz\": 4000, \"seconds\": 0.05, \"volume\": 0.25 }";

        var one = Make($"{{ \"layers\": [{Noise}] }}");
        var two = Make($"{{ \"layers\": [{Noise}, {Noise}] }}");

        Assert.Contains(Enumerable.Range(0, one.Length), index => Math.Abs(two[index] - (2 * one[index])) > 1_000);
    }

    [Fact]
    public void WhenLayersAreTooLoudTogether_ThenTheProblemSaysHowLoud()
    {
        var loud = "{ \"wave\": \"square\", \"startHertz\": 100, \"seconds\": 0.5, \"volume\": 0.9 }";
        Assert.True(SoundRecipe.TryRead($"{{ \"layers\": [{loud}, {loud}] }}", out var layers, out _));

        Assert.False(SoundMaker.TryMake(layers, out _, out var problem));

        Assert.StartsWith("is 1.7", problem, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{", "isn't JSON")]
    [InlineData("[]", "needs \"layers\"")]
    [InlineData("{}", "needs \"layers\"")]
    [InlineData("{ \"layers\": 1 }", "needs \"layers\"")]
    [InlineData("{ \"layers\": [] }", "has 0 layers")]
    [InlineData("{ \"layers\": [], \"loop\": true }", "has \"loop\"")]
    [InlineData("{ \"layers\": [1] }", "has a layer 1 that isn't an object")]
    [InlineData("{ \"layers\": [{}] }", "has a layer 1 that needs \"wave\"")]
    [InlineData("{ \"layers\": [{ \"wave\": \"Sine\" }] }", "has a \"wave\" that isn't")]
    [InlineData("{ \"layers\": [{ \"wave\": 1 }] }", "has a \"wave\" that isn't")]
    [InlineData("{ \"layers\": [{ \"pitch\": 1 }] }", "has \"pitch\"")]
    [InlineData("{ \"layers\": [{ \"startHertz\": 19 }] }", "from 20 to 20000")]
    [InlineData("{ \"layers\": [{ \"endHertz\": 20001 }] }", "from 20 to 20000")]
    [InlineData("{ \"layers\": [{ \"seconds\": 11 }] }", "from 0 to 10")]
    [InlineData("{ \"layers\": [{ \"delaySeconds\": -1 }] }", "from 0 to 10")]
    [InlineData("{ \"layers\": [{ \"volume\": 1.1 }] }", "from 0 to 1")]
    [InlineData("{ \"layers\": [{ \"volume\": \"1\" }] }", "from 0 to 1")]
    [InlineData("{ \"layers\": [{ \"wave\": \"sine\", \"startHertz\": 100, \"seconds\": 0.1, \"fadeInSeconds\": 0.2, \"volume\": 1 }] }", "fades in for 0.2")]
    public void WhenARecipeIsWrong_ThenTheProblemSaysWhat(string json, string expected)
    {
        Assert.False(SoundRecipe.TryRead(json, out _, out var problem));

        Assert.Contains(expected, problem, StringComparison.Ordinal);
    }

    private static string Layer(string wave, string rest)
    {
        return $"{{ \"layers\": [{{ \"wave\": \"{wave}\", {rest} }}] }}";
    }

    private static short[] Make(string recipe)
    {
        Assert.True(SoundRecipe.TryRead(recipe, out var layers, out var problem), problem);
        Assert.True(SoundMaker.TryMake(layers, out var sound, out problem), problem);
        Assert.Equal(1, sound.ChannelCount);
        var samples = new short[sound.Samples.Length / sizeof(short)];
        for (var index = 0; index < samples.Length; index++)
        {
            samples[index] = BinaryPrimitives.ReadInt16LittleEndian(sound.Samples.AsSpan(index * sizeof(short)));
        }

        return samples;
    }

    private static int CountCrossings(ReadOnlySpan<short> samples)
    {
        var count = 0;
        var wasAbove = true;
        foreach (var sample in samples)
        {
            var isAbove = sample > 0 || (sample == 0 && wasAbove);
            count += isAbove != wasAbove ? 1 : 0;
            wasAbove = isAbove;
        }

        return count;
    }
}
