// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class AudioMixerTests : IDisposable
{
    private const int Mono = 1;
    private const int Stereo = 2;
    private const short Quarter = 8_192;
    private const short Loudest = short.MaxValue;
    private const int FadeSampleCount = AudioVoice.FadeSampleCount;
    private const int LongSampleCount = 4 * FadeSampleCount;

    private readonly List<ArrayFrozen<short>> _sounds = [];
    private AudioMixer _mixer;

    public void Dispose()
    {
        foreach (var sound in _sounds)
        {
            sound.Destroy();
        }
    }

    [Fact]
    public void WhenNothingPlays_ThenTheMixIsSilent()
    {
        var mix = new[] { 0.5f, 0.5f, 0.5f, 0.5f };

        _mixer.Mix(mix);

        Assert.Equal([0, 0, 0, 0], mix);
    }

    [Fact]
    public void WhenAMonoSoundPlays_ThenItIsTheSameOnTheLeftAndTheRight()
    {
        _mixer.Play(Create(Quarter, -Quarter), Mono, 1);

        Assert.Equal([0.25f, 0.25f, -0.25f, -0.25f], Mix(2));
    }

    [Fact]
    public void WhenAStereoSoundPlays_ThenItsLeftAndItsRightStayApart()
    {
        _mixer.Play(Create(Quarter, 0, 0, -Quarter), Stereo, 1);

        Assert.Equal([0.25f, 0, 0, -0.25f], Mix(2));
    }

    [Fact]
    public void WhenSoundsPlayTogether_ThenTheyAreAddedAtTheirVolumes()
    {
        _mixer.Play(Create(Quarter), Mono, 1);
        _mixer.Play(Create(Quarter), Mono, 0.5f);

        Assert.Equal([0.375f, 0.375f], Mix(1));
    }

    [Fact]
    public void WhenASoundIsMixedInParts_ThenItGoesOnWhereItWas()
    {
        _mixer.Play(Create(Quarter, 0, -Quarter), Mono, 1);

        Assert.Equal([0.25f, 0.25f], Mix(1));
        Assert.Equal([0, 0, -0.25f, -0.25f], Mix(2));
    }

    [Fact]
    public void WhenASoundEnds_ThenTheRestIsSilentAndItNoLongerPlays()
    {
        _mixer.Play(Create(Quarter), Mono, 1);
        Assert.Equal(1, _mixer.PlayingCount);

        Assert.Equal([0.25f, 0.25f, 0, 0], Mix(2));

        Assert.Equal(0, _mixer.PlayingCount);
    }

    [Fact]
    public void GivenAShortSoundBeforeALongOne_WhenTheShortOneEnds_ThenTheLongOneGoesOn()
    {
        _mixer.Play(Create(Quarter), Mono, 1);
        _mixer.Play(Create(0, Quarter, Quarter), Mono, 1);

        Assert.Equal([0.25f, 0.25f, 0.25f, 0.25f], Mix(2));

        Assert.Equal(1, _mixer.PlayingCount);
        Assert.Equal([0.25f, 0.25f], Mix(1));
    }

    [Fact]
    public void GivenAsManySoundsAsCanPlay_WhenOneMorePlays_ThenTheOldestFadesOut()
    {
        _mixer.Play(CreateLong(Quarter), Mono, 1);
        PlaySilence(AudioMixer.MaximumPlayingCount - 1);

        _mixer.Play(CreateLong(0), Mono, 1);
        var mix = Mix(FadeSampleCount + 1);

        Assert.Equal(AudioMixer.MaximumPlayingCount, _mixer.PlayingCount);
        Assert.Equal(0.25f, mix[0]);
        Assert.Equal(0.125f, mix[FadeSampleCount], 0.001f);
        Assert.Equal(0, mix[^1]);
        AssertHasNoClick(mix, 0.25f / FadeSampleCount);
    }

    [Fact]
    public void GivenManyMoreSoundsThanCanPlay_WhenTheyAreMixed_ThenTheNewestPlay()
    {
        PlaySilence(3 * AudioMixer.MaximumPlayingCount);
        _mixer.Play(CreateLong(Quarter), Mono, 1);

        var mix = Mix(1);

        Assert.Equal(AudioMixer.MaximumPlayingCount, _mixer.PlayingCount);
        Assert.Equal([0.25f, 0.25f], mix);
    }

    [Fact]
    public void WhenTheLoudestSoundsPlayTogether_ThenTheMixStaysInRange()
    {
        for (var i = 0; i < AudioMixer.MaximumPlayingCount; i++)
        {
            _mixer.Play(CreateLong(i % 2 == 0 ? Loudest : (short)(Loudest / 2)), Mono, 1);
        }

        var mix = Mix(LongSampleCount);

        Assert.All(mix, static sample => Assert.InRange(sample, 0.99f, 1));
    }

    [Theory]
    [InlineData(2 * Quarter, Quarter, 1, 0.5f)]
    [InlineData(Quarter, 2 * Quarter, 0.5f, 1)]
    public void GivenOneSideThatIsTooLoud_WhenItIsMixed_ThenBothSidesAreTurnedDownTogether(
        short left,
        short right,
        float expectedLeft,
        float expectedRight)
    {
        _mixer.Play(Create(left, right), Stereo, 4);

        var mix = Mix(1);

        Assert.Equal(expectedLeft, mix[0], 0.0001f);
        Assert.Equal(expectedRight, mix[1], 0.0001f);
    }

    [Fact]
    public void GivenALoudSoundThatEnded_WhenAQuietOneGoesOn_ThenItsVolumeComesBackSlowly()
    {
        var quiet = new short[AudioMixer.SamplesPerSecond];
        Array.Fill(quiet, Quarter);
        _mixer.Play(Create(quiet), Mono, 1);
        _mixer.Play(Create(Loudest), Mono, 4);

        var mix = Mix(AudioMixer.SamplesPerSecond);

        Assert.InRange(mix[2], 0.05f, 0.07f);
        Assert.Equal(0.25f, mix[^1]);
        AssertHasNoClick(mix.AsSpan(2), 0.0001f);
    }

    private static void AssertHasNoClick(ReadOnlySpan<float> mix, float largestStep)
    {
        for (var i = 2; i < mix.Length; i++)
        {
            Assert.InRange(Math.Abs(mix[i] - mix[i - 2]), 0, largestStep * 1.01f);
        }
    }

    private float[] Mix(int sampleCount)
    {
        var mix = new float[sampleCount * AudioMixer.ChannelCount];
        _mixer.Mix(mix);
        return mix;
    }

    private void PlaySilence(int count)
    {
        for (var i = 0; i < count; i++)
        {
            _mixer.Play(CreateLong(0), Mono, 1);
        }
    }

    private ArrayFrozen<short> CreateLong(short sample)
    {
        var samples = new short[LongSampleCount];
        Array.Fill(samples, sample);
        return Create(samples);
    }

    private ArrayFrozen<short> Create(params short[] samples)
    {
        var sound = ArrayFrozen.Create<short>(Memory.Allocator, samples.Length);
        samples.CopyTo(sound.AsSpan());
        _sounds.Add(sound);
        return sound;
    }
}
