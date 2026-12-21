// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

public partial struct AnimationClips
{
    private const ulong HashStart = 14695981039346656037;
    private const ulong HashPrime = 1099511628211;

    public readonly Result<bool> Reload(AnimationClip clip)
    {
        if (!Has(clip) || GetPath(clip).IsEmpty)
        {
            return new Error(ErrorCode.FileMissing, "An animation clip that wasn't added from a file can't be read again."u8);
        }

        Span<byte> pathBytes = stackalloc byte[Files.MaximumPathLength];
        var pathLength = GetPath(clip).Length;
        GetPath(clip).CopyTo(pathBytes);
        var path = pathBytes[..pathLength];
        var file = Files.Open(FileFolder.Assets, path);
        var read = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        if (read.IsError)
        {
            return read.Error;
        }

        var reloaded = ReloadFromBytes(
            clip,
            path,
            block.Bytes);
        Memory.Allocator.Free(block);
        return reloaded.IsError ? reloaded.Error : new Result<bool>(reloaded.Value);
    }

    internal bool TakeIsCooked()
    {
        var isCooked = _cookedCount != Files.AssetsCookedCount;
        _cookedCount = Files.AssetsCookedCount;
        return isCooked;
    }

    private readonly Result<bool> ReloadFromBytes(
        AnimationClip clip,
        ReadOnlySpan<byte> path,
        ReadOnlySpan<byte> bytes)
    {
        var hash = GetHash(bytes);
        ref var clipState = ref _clips[clip.Number - 1];
        if (hash == clipState.CookedHash)
        {
            return new Result<bool>(false);
        }

        clipState.CookedHash = hash;
        if (clipState.IsChanged)
        {
            Log.Info("The animation clip '{0}' was cooked again, but it keeps its edits that aren't saved."u8, path);
            return new Result<bool>(false);
        }

        var added = AddFromBytes(path, bytes);
        if (added.IsError)
        {
            return added.Error;
        }

        if (!HasSameTracks(clip, added.Value))
        {
            _clips.RemoveAt(_clips.Count - 1);
            return Error.Create(ErrorCode.NotSupported, "The parts of the animation clip '{0}' changed, which needs the game to start again."u8, path);
        }

        _clips[added.Value.Number - 1].CookedHash = hash;
        _clips.RemoveAtSwapBack(clip.Number - 1);
        return new Result<bool>(true);
    }

    private readonly bool HasSameTracks(AnimationClip left, AnimationClip right)
    {
        var trackCount = GetTrackCount(left);
        if (trackCount != GetTrackCount(right))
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

    private static ulong GetHash(ReadOnlySpan<byte> bytes)
    {
        var hash = HashStart;
        foreach (var value in bytes)
        {
            hash = (hash ^ value) * HashPrime;
        }

        return hash;
    }
}
