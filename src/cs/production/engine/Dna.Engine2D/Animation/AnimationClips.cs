// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public struct AnimationClips
{
    public const int LargestTrackCount = 64;

    private const int CookedHeaderBytes = sizeof(float) + (2 * sizeof(int));
    private const int CookedKeyBytes = sizeof(int) + (4 * sizeof(float));

    private ArrayDynamic<AnimationClipState> _clips;
    private ArrayDynamic<AnimationTrackState> _tracks;
    private ArrayDynamic<AnimationKey> _keys;

    public readonly bool IsAlive => _clips.IsAlive;

    public readonly int Count => IsAlive ? _clips.Count : 0;

    public static AnimationClips Create()
    {
        return new AnimationClips
        {
            _clips = ArrayDynamic.Create<AnimationClipState>(Memory.Allocator),
            _tracks = ArrayDynamic.Create<AnimationTrackState>(Memory.Allocator),
            _keys = ArrayDynamic.Create<AnimationKey>(Memory.Allocator)
        };
    }

    public readonly Result<AnimationClip> Add(in AnimationClipOptions options, ReadOnlySpan<AnimationKey> keys)
    {
        var duration = options.DurationSeconds;
        if (!(duration > 0) || float.IsInfinity(duration))
        {
            return new Error(ErrorCode.OutOfRange, "An animation clip needs a duration above zero seconds."u8);
        }

        for (var i = 0; i < keys.Length; i++)
        {
            ref readonly var key = ref keys[i];
            if (key.Track < 0 || key.Track >= LargestTrackCount)
            {
                return Error.Create(ErrorCode.OutOfRange, "An animation clip's key {0} is on track {1}: tracks go from 0 up to {2}."u8, i, key.Track, LargestTrackCount - 1);
            }

            if (!(key.Seconds >= 0) || key.Seconds > duration)
            {
                return Error.Create(ErrorCode.OutOfRange, "An animation clip's key {0} is at {1} seconds, outside the clip's {2} seconds."u8, i, key.Seconds, duration);
            }

            if (i > 0 && !IsInOrder(keys[i - 1], key))
            {
                return Error.Create(ErrorCode.OutOfRange, "An animation clip's key {0} is out of order: keys go by track, then by time, each later than the one before."u8, i);
            }
        }

        var trackCount = keys.IsEmpty ? 0 : keys[^1].Track + 1;
        var clip = new AnimationClipState
        {
            FirstTrack = _tracks.Count,
            TrackCount = trackCount,
            DurationSeconds = duration,
            IsLooping = options.IsLooping
        };
        var isAdded = _clips.Add(clip) && AddTracks(keys, trackCount);
        if (!isAdded)
        {
            return new Error(ErrorCode.OutOfMemory, "There's no memory for another animation clip."u8);
        }

        return new AnimationClip(_clips.Count);
    }

    public readonly Result<AnimationClip> AddFromFile(ReadOnlySpan<byte> path)
    {
        var file = Files.Open(FileFolder.Assets, path);
        var read = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        if (read.IsError)
        {
            return read.Error;
        }

        var added = AddFromBytes(path, block.Bytes);
        Memory.Allocator.Free(block);
        if (added.IsError)
        {
            return added.Error;
        }

        return added.Value;
    }

    public void Destroy()
    {
        _clips.Destroy();
        _tracks.Destroy();
        _keys.Destroy();
        this = default;
    }

    internal readonly float GetDurationSeconds(AnimationClip clip)
    {
        return _clips[clip.Number - 1].DurationSeconds;
    }

    internal readonly bool IsLooping(AnimationClip clip)
    {
        return _clips[clip.Number - 1].IsLooping;
    }

    internal readonly bool Has(AnimationClip clip)
    {
        return !clip.IsNone && clip.Number <= Count;
    }

    internal readonly void GetPose(
        AnimationClip clip,
        int track,
        float seconds,
        out float angle,
        out Vector2 offset)
    {
        angle = 0;
        offset = Vector2.Zero;
        if (!Has(clip))
        {
            return;
        }

        ref readonly var clipState = ref _clips[clip.Number - 1];
        if (track < 0 || track >= clipState.TrackCount)
        {
            return;
        }

        ref readonly var trackState = ref _tracks[clipState.FirstTrack + track];
        if (trackState.KeyCount == 0)
        {
            return;
        }

        var keys = _keys.AsSpan().Slice(trackState.FirstKey, trackState.KeyCount);
        GetPoseBetweenKeys(
            keys,
            seconds,
            clipState.DurationSeconds,
            clipState.IsLooping,
            out angle,
            out offset);
    }

    private readonly Result<AnimationClip> AddFromBytes(ReadOnlySpan<byte> path, ReadOnlySpan<byte> bytes)
    {
        var keyCount = bytes.Length < CookedHeaderBytes ? -1 : BinaryPrimitives.ReadInt32LittleEndian(bytes[8..]);
        if (keyCount < 0 || bytes.Length != CookedHeaderBytes + ((long)keyCount * CookedKeyBytes))
        {
            return Error.Create(ErrorCode.FileDamaged, "The animation clip '{0}' isn't one that Assetyard cooked."u8, path);
        }

        var options = new AnimationClipOptions
        {
            DurationSeconds = BinaryPrimitives.ReadSingleLittleEndian(bytes),
            IsLooping = BinaryPrimitives.ReadInt32LittleEndian(bytes[4..]) != 0
        };
        if (keyCount == 0)
        {
            return Add(options, default);
        }

        var block = Memory.Allocator.Allocate<AnimationKey>(keyCount);
        if (block.IsEmpty)
        {
            return Error.Create(ErrorCode.OutOfMemory, "There's no memory left for the {0} keys of the animation clip '{1}'."u8, keyCount, path);
        }

        var keys = block.AsSpan<AnimationKey>();
        for (var i = 0; i < keyCount; i++)
        {
            keys[i] = ReadKey(bytes.Slice(CookedHeaderBytes + (i * CookedKeyBytes), CookedKeyBytes));
        }

        var added = Add(options, keys);
        Memory.Allocator.Free(block);
        if (added.IsError)
        {
            return added.Error;
        }

        return added.Value;
    }

    private static AnimationKey ReadKey(ReadOnlySpan<byte> bytes)
    {
        var offset = new Vector2(BinaryPrimitives.ReadSingleLittleEndian(bytes[12..]), BinaryPrimitives.ReadSingleLittleEndian(bytes[16..]));
        return AnimationKey.Create(
            BinaryPrimitives.ReadInt32LittleEndian(bytes),
            BinaryPrimitives.ReadSingleLittleEndian(bytes[4..]),
            BinaryPrimitives.ReadSingleLittleEndian(bytes[8..]),
            offset);
    }

    private static bool IsInOrder(in AnimationKey previous, in AnimationKey key)
    {
        return previous.Track < key.Track || (previous.Track == key.Track && previous.Seconds < key.Seconds);
    }

    private static void GetPoseBetweenKeys(
        ReadOnlySpan<AnimationKey> keys,
        float seconds,
        float durationSeconds,
        bool isLooping,
        out float angle,
        out Vector2 offset)
    {
        ref readonly var first = ref keys[0];
        ref readonly var last = ref keys[^1];
        if (seconds < first.Seconds || seconds >= last.Seconds)
        {
            if (!isLooping || keys.Length == 1)
            {
                ref readonly var nearest = ref seconds < first.Seconds ? ref first : ref last;
                angle = nearest.Angle;
                offset = nearest.Offset;
                return;
            }

            var lastToFirstSeconds = durationSeconds - last.Seconds + first.Seconds;
            var sinceLast = seconds >= last.Seconds ? seconds - last.Seconds : durationSeconds - last.Seconds + seconds;
            Blend(
                last,
                first,
                sinceLast / lastToFirstSeconds,
                out angle,
                out offset);
            return;
        }

        var next = 1;
        while (keys[next].Seconds <= seconds)
        {
            next++;
        }

        ref readonly var before = ref keys[next - 1];
        ref readonly var after = ref keys[next];
        Blend(
            before,
            after,
            (seconds - before.Seconds) / (after.Seconds - before.Seconds),
            out angle,
            out offset);
    }

    private static void Blend(
        in AnimationKey from,
        in AnimationKey to,
        float fraction,
        out float angle,
        out Vector2 offset)
    {
        angle = from.Angle + ((to.Angle - from.Angle) * fraction);
        offset = Vector2.Lerp(from.Offset, to.Offset, fraction);
    }

    private readonly bool AddTracks(ReadOnlySpan<AnimationKey> keys, int trackCount)
    {
        var keyIndex = 0;
        for (var track = 0; track < trackCount; track++)
        {
            var trackState = new AnimationTrackState
            {
                FirstKey = _keys.Count
            };
            while (keyIndex < keys.Length && keys[keyIndex].Track == track)
            {
                if (!_keys.Add(in keys[keyIndex]))
                {
                    return false;
                }

                trackState.KeyCount++;
                keyIndex++;
            }

            if (!_tracks.Add(trackState))
            {
                return false;
            }
        }

        return true;
    }
}
