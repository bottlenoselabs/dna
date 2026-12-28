// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

public partial struct AnimationClips
{
    [EndsRef]
    public readonly Result<bool> Reload(AnimationClip clip)
    {
        if (!Has(clip) || GetPath(clip).IsEmpty)
        {
            return new Error(ErrorCode.FileMissing, "An animation clip that wasn't added from a file can't be read again."u8);
        }

        var path = GetPath(clip);
        var file = Files.Open(FileFolder.Assets, path);
        var read = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        if (read.IsError)
        {
            return read.Error;
        }

        var reloaded = ReloadFromBytes(clip, block.Bytes);
        Memory.Allocator.Free(block);
        return reloaded.IsError ? reloaded.Error : new Result<bool>(reloaded.Value);
    }

    internal bool TakeIsCooked()
    {
        var isCooked = _cookedCount != Assets.CookedCount;
        _cookedCount = Assets.CookedCount;
        return isCooked;
    }

    private readonly Result<bool> ReloadFromBytes(AnimationClip clip, ReadOnlySpan<byte> bytes)
    {
        var hash = FileHash.Create(bytes);
        ref var clipState = ref _clips[clip.Number - 1];
        var path = clipState.Path.AsSpan();
        if (hash == clipState.CookedHash)
        {
            return new Result<bool>(false);
        }

        if (IsCooked(bytes) && RawFile.HasChanged(path, ReadRawHash(bytes)))
        {
            return new Result<bool>(false);
        }

        clipState.CookedHash = hash;
        if (clipState.IsChanged)
        {
            Log.Info("The animation clip '{0}' was cooked again, but it keeps its edits that aren't saved."u8, path);
            return new Result<bool>(false);
        }

        var read = Read(path, bytes, out var reloaded);
        if (read.IsError)
        {
            return read.Error;
        }

        if (!HasSameTracks(clipState, reloaded))
        {
            Destroy(reloaded);
            return Error.Create(ErrorCode.NotSupported, "The parts of the animation clip '{0}' changed, which needs the game to start again."u8, path);
        }

        Destroy(clipState);
        clipState = reloaded;
        return new Result<bool>(true);
    }

    private static bool HasSameTracks(in AnimationClipState left, in AnimationClipState right)
    {
        var trackCount = left.Tracks.Count;
        if (trackCount != right.Tracks.Count)
        {
            return false;
        }

        for (var track = 0; track < trackCount; track++)
        {
            if (!GetTrackName(left, track).SequenceEqual(GetTrackName(right, track)))
            {
                return false;
            }
        }

        return true;
    }
}
