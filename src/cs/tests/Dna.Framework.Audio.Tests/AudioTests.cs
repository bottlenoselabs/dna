// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
public sealed class AudioTests : IDisposable
{
    private const short Quarter = 8_192;
    private const string Name = "test.sound";
    private const int LongSampleCount = 4 * AudioVoice.FadeSampleCount;

    private readonly TestCookedAssets _assets = new();
    private readonly World _world = World.Create("Audio"u8);

    public AudioTests()
    {
        LogMessages.Capture();
        Assert.False(Audio.Initialize(false).IsError);
        Audio.IsPlaying = true;
        _world.Set(default(SoundQueue));
    }

    public void Dispose()
    {
        _world.Destroy();
        Audio.Shutdown();
        LogMessages.Release();
        _assets.Dispose();
    }

    [Fact]
    public void GivenAudioThatIsInitialized_WhenItIsInitializedAgain_ThenItIsAProblemAndItsSoundsStay()
    {
        var sound = Read(Cook(1, Quarter)).Value;

        var again = Audio.Initialize(false);

        Assert.False(again.IsError);
        Assert.Contains("already initialized", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Assert.True(sound.IsAlive);
    }

    [Fact]
    public void GivenNoMemory_WhenTheAudioIsInitialized_ThenItIsAnError()
    {
        _world.Destroy();
        Audio.Shutdown();
        Memory.Shutdown();

        var result = Audio.Initialize(false);

        TestMemory.InitializeShared();
        Assert.Equal(ErrorCode.NotInitialized, result.Error.Code);
        Assert.False(Audio.IsInitialized);
    }

    [Fact]
    public void GivenAudioThatIsNotInitialized_WhenItIsUsed_ThenNothingHappens()
    {
        Audio.Shutdown();

        Audio.Poll();
        Audio.StopMusic();
        Audio.Shutdown();

        Assert.False(Audio.IsInitialized);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenASoundIsPlayed_ThenItIsHeardAtItsVolume()
    {
        var sound = Read(Cook(1, Quarter)).Value;

        Play(sound, 0.5f);

        Assert.Equal([0.125f, 0.125f, 0, 0], Mix(2));
    }

    [Theory]
    [InlineData(0.5f, 1)]
    [InlineData(1, 0.5f)]
    public void WhenASoundIsPlayedTwiceInAStep_ThenItIsHeardOnceAtTheLouderVolume(float first, float second)
    {
        var sound = Read(Cook(1, Quarter)).Value;
        _world.Get<SoundQueue>().Play(sound, first);
        _world.Get<SoundQueue>().Play(sound, second);

        Audio.Play(_world);

        Assert.Equal([0.25f, 0.25f], Mix(1));
    }

    [Fact]
    public void WhenASoundIsPlayedOnTheLeftAndOnTheRight_ThenEachSideHasItsLouderOne()
    {
        var sound = Read(Cook(1, Quarter)).Value;
        _world.Get<SoundQueue>().Play(sound, new Vector2(1, 0.25f));
        _world.Get<SoundQueue>().Play(sound, new Vector2(0.5f, 0.5f));

        Audio.Play(_world);

        Assert.Equal([0.25f, 0.125f], Mix(1));
    }

    [Fact]
    public void GivenAQueueFullOfSilentSounds_WhenOneThatIsHeardIsPlayed_ThenItIsHeard()
    {
        for (var i = 0; i < SoundQueue.Capacity; i++)
        {
            _world.Get<SoundQueue>().Play(Read(Cook(1, Quarter)).Value, 0);
        }

        Play(Read(Cook(1, Quarter)).Value, 1);

        Assert.Equal([0.25f, 0.25f], Mix(1));
    }

    [Fact]
    public void WhenMoreSoundsArePlayedThanTheQueueHolds_ThenTheRestAreDropped()
    {
        for (var i = 0; i <= SoundQueue.Capacity; i++)
        {
            _world.Get<SoundQueue>().Play(Read(Cook(1, 256)).Value);
        }

        Audio.Play(_world);

        Assert.Equal(SoundQueue.Capacity / 128f, Mix(1)[0], 0.0001f);
    }

    [Theory]
    [InlineData(100, 0.25f)]
    [InlineData(50, 0.0625f)]
    [InlineData(0, 0)]
    [InlineData(200, 0.25f)]
    [InlineData(-1, 0)]
    public void GivenAPlayersVolume_WhenASoundIsPlayed_ThenItsLoudnessIsTheVolumeSquared(int percent, float expected)
    {
        Audio.VolumePercent = percent;
        _ = Mix(1);

        Play(Read(Cook(1, Quarter)).Value, 1);

        Assert.Equal([expected, expected], Mix(1));
    }

    [Fact]
    public void GivenASoundThatPlays_WhenTheVolumeChanges_ThenItGetsThereGradually()
    {
        Play(Read(CookLong(Quarter)).Value, 1);
        _ = Mix(1);

        Audio.VolumePercent = 0;

        Assert.Equal([0.1875f, 0.1875f, 0.125f, 0.125f, 0.0625f, 0.0625f, 0, 0], Mix(4));
        Assert.Equal([0, 0], Mix(1));
    }

    [Fact]
    public void WhenAWorldHasNoQueue_ThenPlayingItDoesNothing()
    {
        _ = _world.Remove<SoundQueue>();

        Audio.Play(_world);

        Assert.Equal([0, 0], Mix(1));
    }

    [Fact]
    public void GivenAGameWithoutSound_WhenASoundIsPlayed_ThenItIsForgotten()
    {
        var sound = Read(Cook(1, Quarter)).Value;
        Audio.IsPlaying = false;
        Play(sound, 1);
        Audio.IsPlaying = true;

        Audio.Play(_world);

        Assert.Equal([0, 0], Mix(1));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenASoundThatPlays_WhenItIsDestroyed_ThenItFadesOutBeforeItsMemoryIsFreed()
    {
        var liveCount = Memory.Allocator.LiveCount;
        var sound = Read(CookLong(Quarter)).Value;
        Play(sound, 1);
        _ = Mix(1);

        sound.Destroy();
        Audio.Poll();
        var isKept = Memory.Allocator.LiveCount > liveCount;
        var mix = Mix(AudioVoice.FadeSampleCount + 1);
        Audio.Poll();

        Assert.False(sound.IsAlive);
        Assert.True(isKept);
        Assert.Equal(0.25f, mix[0]);
        Assert.Equal(0, mix[^1]);
        Assert.Equal(liveCount, Memory.Allocator.LiveCount);
    }

    [Fact]
    public void GivenASoundThatPlaysAndOneThatWaits_WhenTheSoundsAreForgotten_ThenNeitherIsHeardAndTheirMemoryIsFreed()
    {
        var liveCount = Memory.Allocator.LiveCount;
        var playing = Read(CookLong(Quarter)).Value;
        var waiting = Read(CookLong(2 * Quarter)).Value;
        Play(playing, 1);
        _ = Mix(1);
        Play(waiting, 1);

        Audio.ForgetSounds();

        Assert.Equal([0, 0], Mix(1));
        playing.Destroy();
        waiting.Destroy();
        Audio.Poll();
        Assert.Equal(liveCount, Memory.Allocator.LiveCount);
    }

    [Fact]
    public void WhenASoundIsDestroyedTwiceOrWasNeverRead_ThenNothingHappens()
    {
        var sound = Read(Cook(1, Quarter)).Value;

        sound.Destroy();
        sound.Destroy();
        default(Sound).Destroy();

        Assert.False(sound.IsAlive);
        Assert.False(default(Sound).IsAlive);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenSoundsThatPlay_WhenTheAudioShutsDown_ThenTheirMemoryIsFreed()
    {
        Audio.Shutdown();
        var liveCount = Memory.Allocator.LiveCount;
        Assert.False(Audio.Initialize(false).IsError);
        Audio.IsPlaying = true;
        var destroyed = Read(CookLong(Quarter)).Value;
        Play(destroyed, 1);
        Play(Read(CookLong(Quarter)).Value, 1);
        destroyed.Destroy();

        Audio.Shutdown();

        Assert.Equal(liveCount, Memory.Allocator.LiveCount);
    }

    [Fact]
    public void GivenASoundThatPlays_WhenItsFileChanges_ThenTheOldOneFadesOutAndTheNewOnePlaysNext()
    {
        var sound = Read(CookLong(Quarter)).Value;
        Play(sound, 1);
        _ = Mix(1);
        _assets.Write(Name, Cook(1, 2 * Quarter));

        Audio.Reload();
        var faded = Mix(AudioVoice.FadeSampleCount + 1);
        Play(sound, 1);

        Assert.Equal(1UL, Audio.ReloadedCount);
        Assert.Equal(0, faded[^1]);
        Assert.Equal([0.5f, 0.5f], Mix(1));
        Assert.Contains(Name, Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenASoundWhoseFileDidNotChange_WhenSoundsAreReloaded_ThenItIsNotReloaded()
    {
        _ = Read(Cook(1, Quarter)).Value;

        Audio.Reload();

        Assert.Equal(0UL, Audio.ReloadedCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenASound_WhenItsFileIsDamaged_ThenItStaysAsItWas()
    {
        var sound = Read(Cook(1, Quarter)).Value;
        _assets.Write(Name, "damaged"u8);

        Audio.Reload();
        Play(sound, 1);

        Assert.Equal([0.25f, 0.25f], Mix(1));
        Assert.Contains("stays as it was", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAFileThatIsNotASoundIsRead_ThenItIsDamaged()
    {
        var cooked = Cook(1, Quarter, Quarter);

        AssertDamaged([]);
        AssertDamaged(cooked[..7]);
        AssertDamaged(cooked[..^1]);
        AssertDamaged([.. cooked, 0]);
        AssertDamaged(CreateHeader(1, 0));
        AssertDamaged(CreateHeader(0, 1));
        AssertDamaged([.. CreateHeader(3, 1), 0, 0, 0, 0, 0, 0]);
        AssertDamaged(CreateHeader(2, int.MaxValue));
        Assert.True(Sound.ReadFromFile("missing.sound"u8).IsError);
    }

    [Fact]
    public void GivenAsManySoundsAsThereCanBe_WhenOneMoreIsRead_ThenItIsAnError()
    {
        for (var i = 0; i < Audio.MaximumSoundCount; i++)
        {
            Assert.False(Read(Cook(1, Quarter)).IsError);
        }

        Assert.Equal(ErrorCode.OutOfRange, Read(Cook(1, Quarter)).Error.Code);
    }

    private static byte[] CreateHeader(int channelCount, int sampleCount)
    {
        var header = new byte[2 * sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(header, channelCount);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(sizeof(int)), sampleCount);
        return header;
    }

    private static byte[] Cook(int channelCount, params short[] samples)
    {
        return [.. CreateHeader(channelCount, samples.Length / channelCount), .. samples.SelectMany(BitConverter.GetBytes)];
    }

    private static byte[] CookLong(short sample)
    {
        return Cook(1, [.. Enumerable.Repeat(sample, LongSampleCount)]);
    }

    private static float[] Mix(int sampleCount)
    {
        var mix = new float[sampleCount * AudioMixer.ChannelCount];
        Audio.MixNext(mix);
        return mix;
    }

    private void Play(Sound sound, float volume)
    {
        _world.Get<SoundQueue>().Play(sound, volume);
        Audio.Play(_world);
    }

    private void AssertDamaged(byte[] bytes)
    {
        Assert.Equal(ErrorCode.FileDamaged, Read(bytes).Error.Code);
    }

    private Result<Sound> Read(byte[] bytes)
    {
        _assets.Write(Name, bytes);
        return Sound.ReadFromFile(Encoding.UTF8.GetBytes(Name));
    }
}
