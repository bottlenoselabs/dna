// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Text;

namespace bottlenoselabs.Dna.Engine2D.Tests;

[Collection(nameof(Memory))]
public sealed class AnimationClipReloadingTests : IDisposable
{
    private const int SecondKeysOffsetX = 52;
    private const int FirstNameByte = 64;
    private const int DurationOffset = 4;
    private const int MaximumClipCount = 4;

    private readonly string _name = $"reloaded-{Guid.NewGuid():N}.clip2d";
    private readonly string _cookedPath;
    private readonly byte[] _wave;
    private AnimationClips _clips;

    public AnimationClipReloadingTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        Assert.True(Memory.LocalStack.IsAlive);
        _clips = AnimationClips.Create(MaximumClipCount);
        var cookedFolder = System.IO.File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "CookedAssets.txt")).Trim();
        _cookedPath = Path.Combine(cookedFolder, "animation", _name);
        _wave = System.IO.File.ReadAllBytes(Path.Combine(cookedFolder, "animation", "wave.clip2d"));
        System.IO.File.WriteAllBytes(_cookedPath, _wave);
    }

    public void Dispose()
    {
        _clips.Destroy();
        Memory.Shutdown();
        System.IO.File.Delete(_cookedPath);
    }

    [Fact]
    public void GivenAClipThatWasCookedAgain_WhenItIsReloaded_ThenItIsReadAgainUnderItsId()
    {
        var clip = AddClip();
        var other = AddClip();
        CookWithOffset(7);

        var reloaded = _clips.Reload(clip);

        Assert.False(reloaded.IsError);
        Assert.True(reloaded.Value);
        Assert.Equal(2, _clips.Count);
        AssertOffsetHalfway(clip, 3.5f);
        AssertOffsetHalfway(other, 2);
        Assert.True(_clips.TryFindTrack(clip, "Arm"u8, out var arm));
        Assert.Equal(1, arm);
    }

    [Fact]
    public void GivenAsManyClipsAsThereCanBe_WhenOneIsReloaded_ThenItIsReadAgain()
    {
        var clip = AddClip();
        while (_clips.Count < MaximumClipCount)
        {
            _ = AddClip();
        }

        CookWithOffset(7);

        Assert.True(_clips.Reload(clip).Value);
        AssertOffsetHalfway(clip, 3.5f);
    }

    [Fact]
    public void GivenAClip_WhenItIsReloaded_ThenItTakesNoMoreMemory()
    {
        var clip = AddClip();
        var liveCount = Memory.Allocator.LiveCount;
        var allocatedBytes = Memory.Allocator.AllocatedBytes;
        CookWithOffset(7);

        Assert.True(_clips.Reload(clip).Value);

        Assert.Equal(liveCount, Memory.Allocator.LiveCount);
        Assert.Equal(allocatedBytes, Memory.Allocator.AllocatedBytes);
    }

    [Theory]
    [InlineData(DurationOffset)]
    [InlineData(FirstNameByte)]
    public void GivenAClipWhoseNewFileDoesNotFit_WhenItIsReloaded_ThenItTakesNoMoreMemory(int changedByte)
    {
        var clip = AddClip();
        var liveCount = Memory.Allocator.LiveCount;
        _wave.AsSpan(changedByte, sizeof(float)).Clear();
        CookWithOffset(7);

        Assert.True(_clips.Reload(clip).IsError);

        Assert.Equal(liveCount, Memory.Allocator.LiveCount);
        AssertOffsetHalfway(clip, 2);
    }

    [Fact]
    public void GivenAClipThatDidNotChange_WhenItIsReloaded_ThenItIsNotReadAgain()
    {
        var clip = AddClip();

        var reloaded = _clips.Reload(clip);

        Assert.False(reloaded.IsError);
        Assert.False(reloaded.Value);
    }

    [Fact]
    public void GivenAClipThatCouldNotBeReloaded_WhenItIsReloadedAgain_ThenItsFileIsNotReadAgain()
    {
        var clip = AddClip();
        System.IO.File.WriteAllText(_cookedPath, "Not a clip.");
        Assert.True(_clips.Reload(clip).IsError);

        var reloaded = _clips.Reload(clip);

        Assert.False(reloaded.IsError);
        Assert.False(reloaded.Value);
    }

    [Fact]
    public void GivenAClipWhoseFileIsDamaged_WhenItIsReloaded_ThenItStaysAsItWasUntilItIsCookedAgain()
    {
        var clip = AddClip();
        System.IO.File.WriteAllText(_cookedPath, "Not a clip.");

        Assert.Equal(ErrorCode.FileDamaged, _clips.Reload(clip).Error.Code);
        AssertOffsetHalfway(clip, 2);

        CookWithOffset(7);
        Assert.True(_clips.Reload(clip).Value);
        AssertOffsetHalfway(clip, 3.5f);
    }

    [Fact]
    public void GivenAClipWhoseNewKeyIsNotFinite_WhenItIsReloaded_ThenItStaysAsItWas()
    {
        var clip = AddClip();
        CookWithOffset(float.NaN);

        var reloaded = _clips.Reload(clip);

        Assert.Equal(ErrorCode.OutOfRange, reloaded.Error.Code);
        AssertOffsetHalfway(clip, 2);
    }

    [Fact]
    public void GivenAClipOfAnotherVersion_WhenItIsAdded_ThenItsFileIsDamaged()
    {
        _wave[0]--;
        System.IO.File.WriteAllBytes(_cookedPath, _wave);

        var added = _clips.AddFromFile(Encoding.UTF8.GetBytes("animation/" + _name));

        Assert.Equal(ErrorCode.FileDamaged, added.Error.Code);
    }

    [Fact]
    public void GivenAClipWhosePartsChanged_WhenItIsReloaded_ThenItStaysAsItWas()
    {
        var clip = AddClip();
        _wave[FirstNameByte] = (byte)'C';
        CookWithOffset(7);

        Assert.Equal(ErrorCode.NotSupported, _clips.Reload(clip).Error.Code);

        Assert.Equal(1, _clips.Count);
        AssertOffsetHalfway(clip, 2);
        Assert.True(_clips.TryFindTrack(clip, "Body"u8, out _));
    }

    [Fact]
    public void GivenAClipThatWasAddedInCode_WhenItIsReloaded_ThenItsFileIsMissing()
    {
        var options = new AnimationClipOptions { DurationSeconds = 1 };
        var inCode = _clips.Add(options, default).Value;

        Assert.Equal(ErrorCode.FileMissing, _clips.Reload(inCode).Error.Code);
    }

    [Fact]
    public void WhenNoClipIsReloaded_ThenItsFileIsMissing()
    {
        Assert.Equal(ErrorCode.FileMissing, _clips.Reload(default).Error.Code);
    }

    private void AssertOffsetHalfway(AnimationClip clip, float offsetX)
    {
        _clips.GetPose(
            clip,
            1,
            0.5f,
            out _,
            out var offset);
        Assert.Equal(new Vector2(offsetX, 0), offset);
    }

    private AnimationClip AddClip()
    {
        var added = _clips.AddFromFile(Encoding.UTF8.GetBytes("animation/" + _name));
        Assert.False(added.IsError);
        return added.Value;
    }

    private void CookWithOffset(float offsetX)
    {
        BinaryPrimitives.WriteSingleLittleEndian(_wave.AsSpan(SecondKeysOffsetX), offsetX);
        System.IO.File.WriteAllBytes(_cookedPath, _wave);
    }
}
