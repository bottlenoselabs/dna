// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class MusicTests : IDisposable
{
    private const short Quarter = 8_192;
    private const int Second = MusicStream.FadeSampleCount;
    private const int ManyTimes = 100;

    private readonly TestCookedAssets _assets = new();

    public MusicTests()
    {
        LogMessages.Capture();
        Assert.False(Audio.Initialize(false).IsError);
        Audio.IsPlaying = true;
    }

    public void Dispose()
    {
        Audio.Shutdown();
        LogMessages.Release();
        _assets.Dispose();
    }

    [Fact]
    public void WhenMusicStarts_ThenItFadesIn()
    {
        Play("a", 1, Quarter);

        var mix = Mix(Second + 1);

        Assert.Equal(0, mix[0]);
        Assert.Equal(0.125f, mix[Second], 0.0001f);
        Assert.Equal(0.25f, mix[^1], 0.0001f);
    }

    [Fact]
    public void WhenMusicEnds_ThenItStartsAgainWithoutAGap()
    {
        Play("a", 1, Quarter, -Quarter, 0);

        _ = Mix(Second);

        Assert.Equal([0.25f, 0.25f, -0.25f, -0.25f, 0, 0, 0.25f, 0.25f], Mix(4));
    }

    [Fact]
    public void WhenMusicIsStereo_ThenEachSideHasItsOwn()
    {
        Play("a", 2, Quarter, 0);

        _ = Mix(Second);

        Assert.Equal([0.25f, 0, 0.25f, 0], Mix(2));
    }

    [Fact]
    public void GivenMusicLongerThanWhatIsReadAhead_WhenItPlays_ThenEverySampleIsHeardInOrder()
    {
        var samples = Enumerable.Range(0, 5 * Second / 2).Select(static index => (short)(index % 32_749)).ToArray();
        Play("a", 1, samples);
        _ = Mix(Second);

        const int count = 1_300;
        for (var start = Second; start < 6 * Second; start += count)
        {
            var expected = new float[count * AudioMixer.ChannelCount];
            for (var i = 0; i < expected.Length; i++)
            {
                expected[i] = samples[(start + (i / AudioMixer.ChannelCount)) % samples.Length] / 32_768f;
            }

            Assert.Equal(expected, Mix(count));
        }
    }

    [Fact]
    public void WhenOtherMusicIsPlayed_ThenOneFadesOutWhileTheOtherFadesIn()
    {
        Play("a", 1, Quarter);
        _ = Mix(Second);

        Play("b", 1, -Quarter);

        var mix = Mix(Second + 1);
        Assert.Equal(0.25f, mix[0]);
        Assert.Equal(0, mix[Second], 0.0001f);
        Assert.Equal(-0.25f, mix[^1], 0.0001f);
    }

    [Fact]
    public void GivenMusicThatPlays_WhenItIsPlayedAgain_ThenItGoesOn()
    {
        Play("a", 1, Quarter, 0);
        _ = Mix(Second + 1);

        Assert.False(Audio.PlayMusic(GetPath("a")).IsError);

        Assert.Equal([0, 0, 0.25f, 0.25f], Mix(2));
    }

    [Fact]
    public void WhenMusicStops_ThenItFadesOutAndCanBePlayedAgain()
    {
        Play("a", 1, Quarter);
        _ = Mix(Second);

        Audio.StopMusic();

        var mix = Mix(Second + 1);
        Assert.Equal(0.25f, mix[0]);
        Assert.Equal(0.125f, mix[Second], 0.0001f);
        Assert.Equal(0, mix[^1]);
        Assert.False(Audio.ReadMusicAhead());
        Play("a", 1, Quarter);
        var again = Mix(Second + 1);
        Assert.Equal(0, again[0]);
        Assert.Equal(0.25f, again[^1], 0.0001f);
    }

    [Fact]
    public void GivenAFileThatIsReadLate_WhenMusicPlays_ThenItIsSilentAndGoesOnWhereItWas()
    {
        Play("a", 1, [.. Enumerable.Repeat(Quarter, Second), .. Enumerable.Repeat((short)-Quarter, Second)]);
        _ = Mix(Second);

        var late = MixWithoutReading(2);

        Assert.Equal([0, 0, 0, 0], late);
        Assert.Equal([-0.25f, -0.25f], Mix(1));
    }

    [Fact]
    public void WhenMusicChangesTwiceAtOnce_ThenTheLastOnePlaysOnceThereIsRoom()
    {
        Play("a", 1, Quarter);
        _ = Mix(Second);
        Play("b", 1, Quarter);
        Play("c", 1, -Quarter);
        Audio.Poll();
        Assert.Equal(0.25f, Mix(Second)[0]);
        Assert.False(Audio.ReadMusicAhead());

        Audio.Poll();

        Assert.Equal(-0.25f, Mix(Second + 1)[^1], 0.0001f);
    }

    [Fact]
    public void WhenAFileThatIsNotMusicIsPlayed_ThenItIsAnErrorOnce()
    {
        var missing = Audio.PlayMusic("missing.music"u8);
        Write("a", [1, 0, 0, 0, 2, 0, 0, 0, 1, 2]);
        var damaged = Audio.PlayMusic(GetPath("a"));

        Assert.Equal(ErrorCode.FileMissing, missing.Error.Code);
        Assert.Equal(ErrorCode.FileDamaged, damaged.Error.Code);
        Assert.False(Audio.PlayMusic(GetPath("a")).IsError);
        Assert.All(Mix(1), static sample => Assert.Equal(0, sample));
    }

    [Fact]
    public void GivenAGameWithoutSound_WhenMusicIsPlayed_ThenOnlyItsFileIsChecked()
    {
        Audio.IsPlaying = false;
        var liveCount = Memory.Allocator.LiveCount;

        Play("a", 1, Quarter);

        Assert.Equal(liveCount, Memory.Allocator.LiveCount);
        Assert.False(Audio.ReadMusicAhead());
        Assert.True(Audio.PlayMusic("missing.music"u8).IsError);
    }

    [Fact]
    public void GivenMusicThatPlaysAndMusicThatWaits_WhenTheAudioShutsDown_ThenTheirMemoryIsFreed()
    {
        Audio.Shutdown();
        var liveCount = Memory.Allocator.LiveCount;
        Assert.False(Audio.Initialize(false).IsError);
        Audio.IsPlaying = true;
        Play("a", 1, Quarter);
        Play("b", 1, Quarter);
        Play("c", 1, Quarter);

        Audio.Shutdown();

        Assert.Equal(liveCount, Memory.Allocator.LiveCount);
    }

    [Fact]
    public void GivenMusicThatWaits_WhenItIsStoppedManyTimes_ThenNoFileStaysOpen()
    {
        Play("a", 1, Quarter);
        Play("b", 1, Quarter);
        Write("c", Cook(1, [Quarter]));
        var before = OpenFiles.Count();

        for (var i = 0; i < ManyTimes; i++)
        {
            Assert.False(Audio.PlayMusic(GetPath("c")).IsError);
            Audio.StopMusic();
        }

        Assert.InRange(OpenFiles.Count() - before, int.MinValue, ManyTimes / 2);
    }

    [Fact]
    public void GivenMusicThatWaits_WhenTheAudioShutsDownManyTimes_ThenNoFileStaysOpen()
    {
        Play("a", 1, Quarter);
        Play("b", 1, Quarter);
        Play("c", 1, Quarter);
        var before = OpenFiles.Count();

        for (var i = 0; i < ManyTimes; i++)
        {
            Audio.Shutdown();
            Assert.False(Audio.Initialize(false).IsError);
            Audio.IsPlaying = true;
            Assert.False(Audio.PlayMusic(GetPath("a")).IsError);
            Assert.False(Audio.PlayMusic(GetPath("b")).IsError);
            Assert.False(Audio.PlayMusic(GetPath("c")).IsError);
        }

        Assert.InRange(OpenFiles.Count() - before, int.MinValue, ManyTimes / 2);
    }

    [Theory]
    [InlineData(100, 100, 0.25f, 0.5f)]
    [InlineData(50, 100, 0.0625f, 0.5f)]
    [InlineData(100, 50, 0.25f, 0.125f)]
    [InlineData(0, 0, 0, 0)]
    public void GivenMusicAndAnEffect_WhenTheirVolumesAreSet_ThenEachChangesOnlyItsOwn(
        int musicPercent,
        int effectsPercent,
        float expectedMusic,
        float expectedEffect)
    {
        Audio.MusicVolumePercent = musicPercent;
        Audio.EffectsVolumePercent = effectsPercent;
        Play("a", 2, Quarter, 0);
        _ = Mix(Second);

        PlayEffect([0, 2 * Quarter]);

        Assert.Equal([expectedMusic, expectedEffect], Mix(1));
    }

    [Fact]
    public void GivenMusicThatPlays_WhenItsVolumeChanges_ThenItGetsThereGradually()
    {
        Play("a", 1, Quarter);
        _ = Mix(Second);

        Audio.MusicVolumePercent = 0;

        Assert.Equal([0.1875f, 0.1875f, 0.125f, 0.125f, 0.0625f, 0.0625f, 0, 0], Mix(4));
        Assert.Equal([0, 0], Mix(1));
    }

    private static float[] Mix(int sampleCount)
    {
        _ = Audio.ReadMusicAhead();
        if (sampleCount <= Second)
        {
            return MixWithoutReading(sampleCount);
        }

        var first = MixWithoutReading(Second);
        return [.. first, .. Mix(sampleCount - Second)];
    }

    private static byte[] Cook(int channelCount, short[] samples)
    {
        var header = new byte[CookedSound.HeaderSize];
        BinaryPrimitives.WriteInt32LittleEndian(header, channelCount);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(sizeof(int)), samples.Length / channelCount);
        return [.. header, .. samples.SelectMany(BitConverter.GetBytes)];
    }

    private static float[] MixWithoutReading(int sampleCount)
    {
        var mix = new float[sampleCount * AudioMixer.ChannelCount];
        Audio.MixNext(mix);
        return mix;
    }

    private void PlayEffect(short[] leftAndRight)
    {
        Write("effect", Cook(2, leftAndRight));
        var world = World.Create("Effect"u8);
        world.Set(default(SoundQueue));
        world.Get<SoundQueue>().Play(Sound.ReadFromFile(GetPath("effect")).Value);
        Audio.Play(world);
        world.Destroy();
    }

    private void Play(
        string name,
        int channelCount,
        params short[] samples)
    {
        Write(name, Cook(channelCount, samples));
        Assert.False(Audio.PlayMusic(GetPath(name)).IsError);
    }

    private void Write(string name, byte[] bytes)
    {
        _assets.Write($"{name}.music", bytes);
    }

    private byte[] GetPath(string name)
    {
        return Encoding.UTF8.GetBytes($"{name}.music");
    }
}
