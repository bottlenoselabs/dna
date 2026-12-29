// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Text;

namespace bottlenoselabs.Dna.Engine2D.Tests;

[Collection(nameof(Memory))]
public sealed class AnimationClipReloadingTests : IDisposable
{
    private const string Raw = "{}";
    private const int RawHashOffset = 20;
    private const int SecondKeysOffsetX = 60;
    private const int FirstNameByte = 72;
    private const int DurationOffset = 4;
    private const int MaximumClipCount = 4;

    private readonly string _name = $"reloaded-{Guid.NewGuid():N}.clip2d";
    private readonly string _cookedPath;
    private readonly string _rawPath;
    private readonly byte[] _wave;
    private AnimationClips _clips;

    public AnimationClipReloadingTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        Assert.True(Memory.LocalStack.IsAlive);
        _clips = AnimationClips.Create(MaximumClipCount);
        var cookedFolder = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "CookedAssets.txt")).Trim();
        _cookedPath = Path.Combine(cookedFolder, "animation", _name);
        _wave = File.ReadAllBytes(Path.Combine(cookedFolder, "animation", "wave.clip2d"));
        BinaryPrimitives.WriteUInt64LittleEndian(_wave.AsSpan(RawHashOffset), FileHash.Create(Encoding.UTF8.GetBytes(Raw)));
        File.WriteAllBytes(_cookedPath, _wave);
        _rawPath = Path.GetFullPath(Path.Combine(cookedFolder, "..", "raw", "animation", _name + ".json"));
        File.WriteAllText(_rawPath, Raw);
    }

    public void Dispose()
    {
        _clips.Destroy();
        Memory.Shutdown();
        File.Delete(_cookedPath);
        File.Delete(_rawPath);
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
        Assert.Equal(new Vector2(7, 0), _clips.GetKeys(clip, 1)[1].Offset);
        Assert.Equal(new Vector2(4, 0), _clips.GetKeys(other, 1)[1].Offset);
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
        Assert.Equal(new Vector2(7, 0), _clips.GetKeys(clip, 1)[1].Offset);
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
        Assert.Equal(new Vector2(4, 0), _clips.GetKeys(clip, 1)[1].Offset);
    }

    [Fact]
    public void GivenAReloadedClip_WhenKeysAreEdited_ThenTheOtherClipsKeysStay()
    {
        var clip = AddClip();
        var other = AddClip();
        CookWithOffset(7);
        Assert.True(_clips.Reload(clip).Value);

        Assert.False(_clips.AddKey(clip, AnimationKey.Create(0, 0.5f, 0, Vector2.Zero)).IsError);
        Assert.False(_clips.RemoveKey(other, 1, 0).IsError);

        Assert.Equal(1, _clips.GetKeys(clip, 0).Length);
        Assert.Equal(new Vector2(7, 0), _clips.GetKeys(clip, 1)[1].Offset);
        Assert.Equal(0, _clips.GetKeys(other, 0).Length);
        Assert.Equal(new Vector2(4, 0), _clips.GetKeys(other, 1)[0].Offset);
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
    public void GivenAClipWithEditsThatAreNotSaved_WhenItIsReloaded_ThenItKeepsThem()
    {
        var clip = AddClip();
        Assert.False(_clips.SetKey(clip, 1, AnimationKey.Create(1, 1, 0, new Vector2(9, 9))).IsError);
        CookWithOffset(7);

        Assert.False(_clips.Reload(clip).Value);

        Assert.Equal(new Vector2(9, 9), _clips.GetKeys(clip, 1)[1].Offset);
    }

    [Fact]
    public void GivenAClipWithAnAddedKey_WhenItIsReloaded_ThenItKeepsTheKey()
    {
        var clip = AddClip();
        Assert.False(_clips.AddKey(clip, AnimationKey.Create(0, 0.5f, 0, Vector2.Zero)).IsError);
        CookWithOffset(7);

        Assert.False(_clips.Reload(clip).Value);

        Assert.Equal(1, _clips.GetKeys(clip, 0).Length);
    }

    [Fact]
    public void GivenAClipThatCouldNotBeReloaded_WhenItIsReloadedAgain_ThenItsFileIsNotReadAgain()
    {
        var clip = AddClip();
        File.WriteAllText(_cookedPath, "Not a clip.");
        Assert.True(_clips.Reload(clip).IsError);

        var reloaded = _clips.Reload(clip);

        Assert.False(reloaded.IsError);
        Assert.False(reloaded.Value);
    }

    [Fact]
    public void GivenAClipWhoseFileIsDamaged_WhenItIsReloaded_ThenItStaysAsItWasUntilItIsCookedAgain()
    {
        var clip = AddClip();
        File.WriteAllText(_cookedPath, "Not a clip.");

        Assert.Equal(ErrorCode.FileDamaged, _clips.Reload(clip).Error.Code);
        Assert.Equal(new Vector2(4, 0), _clips.GetKeys(clip, 1)[1].Offset);

        CookWithOffset(7);
        Assert.True(_clips.Reload(clip).Value);
        Assert.Equal(new Vector2(7, 0), _clips.GetKeys(clip, 1)[1].Offset);
    }

    [Fact]
    public void GivenAClipWhosePartsChanged_WhenItIsReloaded_ThenItStaysAsItWas()
    {
        var clip = AddClip();
        _wave[FirstNameByte] = (byte)'C';
        CookWithOffset(7);

        Assert.Equal(ErrorCode.NotSupported, _clips.Reload(clip).Error.Code);

        Assert.Equal(1, _clips.Count);
        Assert.Equal(new Vector2(4, 0), _clips.GetKeys(clip, 1)[1].Offset);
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

    private AnimationClip AddClip()
    {
        var added = _clips.AddFromFile(Encoding.UTF8.GetBytes("animation/" + _name));
        Assert.False(added.IsError);
        return added.Value;
    }

    private void CookWithOffset(float offsetX)
    {
        BinaryPrimitives.WriteSingleLittleEndian(_wave.AsSpan(SecondKeysOffsetX), offsetX);
        File.WriteAllBytes(_cookedPath, _wave);
    }
}
