// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public partial struct AnimationClips
{
    public const int LargestTrackCount = 64;

    private const int CookedVersion = 1;
    private const int CookedHeaderBytes = (4 * sizeof(int)) + sizeof(float) + sizeof(ulong);
    private const int CookedKeyBytes = sizeof(int) + (4 * sizeof(float));

    private ArrayBounded<AnimationClipState> _clips;
    private int _cookedCount;

    public readonly bool IsAlive => _clips.IsAlive;

    public readonly int Count => IsAlive ? _clips.Count : 0;

    public static AnimationClips Create(int maximumCount)
    {
        return new AnimationClips { _clips = ArrayBounded.Create<AnimationClipState>(Memory.Allocator, maximumCount) };
    }

    public readonly Result<AnimationClip> Add(in AnimationClipOptions options, ReadOnlySpan<AnimationKey> keys)
    {
        if (_clips.Count == _clips.Capacity)
        {
            return CreateFullError();
        }

        var trackCount = keys.IsEmpty ? 0 : keys[^1].Track + 1;
        var check = CheckClip(options, keys, trackCount);
        if (check.IsError)
        {
            return check.Error;
        }

        var clip = new AnimationClipState
        {
            Tracks = CreateTracks(keys, trackCount, default),
            Keys = CreateCopy(keys),
            Names = CreateCopy<byte>(default),
            Path = CreateCopy<byte>(default),
            DurationSeconds = options.DurationSeconds,
            IsLooping = options.IsLooping
        };
        _ = _clips.Add(clip);
        return new AnimationClip(_clips.Count);
    }

    public readonly Result<AnimationClip> AddFromFile(ReadOnlySpan<byte> path)
    {
        if (_clips.Count == _clips.Capacity)
        {
            return CreateFullError();
        }

        var file = Files.Open(FileFolder.Assets, path);
        var fileRead = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        if (fileRead.IsError)
        {
            return fileRead.Error;
        }

        var clipRead = Read(path, block.Bytes, out var clip);
        Memory.Allocator.Free(block);
        if (clipRead.IsError)
        {
            return clipRead.Error;
        }

        _ = _clips.Add(clip);
        return new AnimationClip(_clips.Count);
    }

    public readonly bool TryFindTrack(
        AnimationClip clip,
        ReadOnlySpan<byte> name,
        out int track)
    {
        track = 0;
        if (!Has(clip) || name.IsEmpty)
        {
            return false;
        }

        ref readonly var clipState = ref _clips[clip.Number - 1];
        for (var i = 0; i < clipState.Tracks.Count; i++)
        {
            if (GetTrackName(clipState, i).SequenceEqual(name))
            {
                track = i;
                return true;
            }
        }

        return false;
    }

    public readonly ReadOnlySpan<AnimationKey> GetKeys(AnimationClip clip, int track)
    {
        if (!HasTrack(clip, track))
        {
            return default;
        }

        ref readonly var clipState = ref _clips[clip.Number - 1];
        return GetKeys(clipState, clipState.Tracks[track]);
    }

    public readonly Result<int> AddKey(AnimationClip clip, in AnimationKey key)
    {
        var check = CheckKey(clip, key);
        if (check.IsError)
        {
            return check.Error;
        }

        var keys = GetKeys(clip, key.Track);
        var index = 0;
        while (index < keys.Length && keys[index].Seconds < key.Seconds)
        {
            index++;
        }

        if (index < keys.Length && keys[index].Seconds == key.Seconds)
        {
            return Error.Create(ErrorCode.OutOfRange, "An animation clip's track {0} already has a key at {1} seconds."u8, key.Track, key.Seconds);
        }

        ref var clipState = ref _clips[clip.Number - 1];
        ArrayFrozenFunctions.Insert(ref clipState.Keys, clipState.Tracks[key.Track].FirstKey + index, key);
        ChangeKeyCount(clipState, key.Track, 1);
        clipState.IsChanged = true;
        return new Result<int>(index);
    }

    public readonly Result SetKey(
        AnimationClip clip,
        int index,
        in AnimationKey key)
    {
        var check = CheckKey(clip, key);
        if (check.IsError)
        {
            return check.Error;
        }

        var keys = GetKeys(clip, key.Track);
        if (index < 0 || index >= keys.Length)
        {
            return CreateNoKeyError(key.Track, index);
        }

        var isAfterPrevious = index == 0 || keys[index - 1].Seconds < key.Seconds;
        var isBeforeNext = index == keys.Length - 1 || key.Seconds < keys[index + 1].Seconds;
        if (!isAfterPrevious || !isBeforeNext)
        {
            return Error.Create(ErrorCode.OutOfRange, "An animation clip's key {0} can't move to {1} seconds: it stays between the keys before and after it."u8, index, key.Seconds);
        }

        ref var clipState = ref _clips[clip.Number - 1];
        ref var changed = ref clipState.Keys[clipState.Tracks[key.Track].FirstKey + index];
        changed.Seconds = key.Seconds;
        changed.Angle = key.Angle;
        changed.Offset = key.Offset;
        clipState.IsChanged = true;
        return Result.Success;
    }

    public readonly Result RemoveKey(
        AnimationClip clip,
        int track,
        int index)
    {
        if (index < 0 || index >= GetKeys(clip, track).Length)
        {
            return CreateNoKeyError(track, index);
        }

        ref var clipState = ref _clips[clip.Number - 1];
        ArrayFrozenFunctions.RemoveAt(ref clipState.Keys, clipState.Tracks[track].FirstKey + index);
        ChangeKeyCount(clipState, track, -1);
        clipState.IsChanged = true;
        return Result.Success;
    }

    public readonly Result SaveToRawFile(AnimationClip clip)
    {
        return SaveToRawFile(clip, false);
    }

    public void Destroy()
    {
        if (IsAlive)
        {
            foreach (ref readonly var clip in _clips)
            {
                Destroy(clip);
            }
        }

        _clips.Destroy();
        this = default;
    }

    internal readonly Result SaveOverRawFile(AnimationClip clip)
    {
        return SaveToRawFile(clip, true);
    }

    internal readonly float GetDurationSeconds(AnimationClip clip)
    {
        return _clips[clip.Number - 1].DurationSeconds;
    }

    internal readonly bool IsLooping(AnimationClip clip)
    {
        return _clips[clip.Number - 1].IsLooping;
    }

    internal readonly bool IsChanged(AnimationClip clip)
    {
        return _clips[clip.Number - 1].IsChanged;
    }

    internal readonly ulong GetRawHash(AnimationClip clip)
    {
        return _clips[clip.Number - 1].RawHash;
    }

    internal readonly bool Has(AnimationClip clip)
    {
        return !clip.IsNone && clip.Number <= Count;
    }

    internal readonly ReadOnlySpan<byte> GetPath(AnimationClip clip)
    {
        return _clips[clip.Number - 1].Path.AsSpan();
    }

    internal readonly int GetTrackCount(AnimationClip clip)
    {
        return _clips[clip.Number - 1].Tracks.Count;
    }

    internal readonly ReadOnlySpan<byte> GetTrackName(AnimationClip clip, int track)
    {
        return GetTrackName(_clips[clip.Number - 1], track);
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
        if (track < 0 || track >= clipState.Tracks.Count)
        {
            return;
        }

        ref readonly var trackState = ref clipState.Tracks[track];
        if (trackState.KeyCount == 0)
        {
            return;
        }

        GetPoseBetweenKeys(
            GetKeys(clipState, trackState),
            seconds,
            clipState.DurationSeconds,
            clipState.IsLooping,
            out angle,
            out offset);
    }

    private static ReadOnlySpan<AnimationKey> GetKeys(in AnimationClipState clip, in AnimationTrackState track)
    {
        return clip.Keys.AsSpan().Slice(track.FirstKey, track.KeyCount);
    }

    private static ReadOnlySpan<byte> GetTrackName(in AnimationClipState clip, int track)
    {
        ref readonly var trackState = ref clip.Tracks[track];
        return clip.Names.AsSpan().Slice(trackState.FirstNameByte, trackState.NameBytes);
    }

    private static void ChangeKeyCount(
        in AnimationClipState clip,
        int track,
        int change)
    {
        clip.Tracks[track].KeyCount += change;
        foreach (ref var trackState in clip.Tracks.AsSpan()[(track + 1)..])
        {
            trackState.FirstKey += change;
        }
    }

    private static void Destroy(in AnimationClipState clip)
    {
        clip.Tracks.Destroy();
        clip.Keys.Destroy();
        clip.Names.Destroy();
        clip.Path.Destroy();
    }

    private static Error CreateNoKeyError(int track, int index)
    {
        return Error.Create(ErrorCode.OutOfRange, "An animation clip has no key {0} on its track {1}."u8, index, track);
    }

    private readonly bool HasTrack(AnimationClip clip, int track)
    {
        return Has(clip) && track >= 0 && track < _clips[clip.Number - 1].Tracks.Count;
    }

    private readonly Result CheckKey(AnimationClip clip, in AnimationKey key)
    {
        if (!HasTrack(clip, key.Track))
        {
            return Error.Create(ErrorCode.OutOfRange, "An animation clip has no track {0} for a key."u8, key.Track);
        }

        var duration = _clips[clip.Number - 1].DurationSeconds;
        if (!(key.Seconds >= 0) || key.Seconds > duration)
        {
            return Error.Create(ErrorCode.OutOfRange, "An animation clip's key is at {0} seconds, outside the clip's {1} seconds."u8, key.Seconds, duration);
        }

        return Result.Success;
    }

    private readonly Error CreateFullError()
    {
        return Error.Create(ErrorCode.OutOfRange, "There can be {0} animation clips at most, as AnimationClips.Create was told."u8, _clips.Capacity);
    }

    private readonly Result SaveToRawFile(AnimationClip clip, bool isReplacingChanges)
    {
        if (!Has(clip) || GetPath(clip).IsEmpty)
        {
            return new Error(ErrorCode.FileMissing, "An animation clip that wasn't added from a file has no raw file to save to."u8);
        }

        ref var clipState = ref _clips[clip.Number - 1];
        if (!Game.IsReplaying)
        {
            var saved = AnimationClipRawFile.Save(this, clip, isReplacingChanges);
            if (saved.IsError)
            {
                return saved.Error;
            }

            clipState.RawHash = saved.Value;
        }

        clipState.IsChanged = false;
        return Result.Success;
    }

    private static Result Read(
        ReadOnlySpan<byte> path,
        ReadOnlySpan<byte> bytes,
        out AnimationClipState clip)
    {
        clip = default;
        if (!IsCooked(bytes))
        {
            return Error.Create(ErrorCode.FileDamaged, "The animation clip '{0}' isn't one that Assetyard cooked."u8, path);
        }

        var options = new AnimationClipOptions
        {
            DurationSeconds = BinaryPrimitives.ReadSingleLittleEndian(bytes[4..]),
            IsLooping = BinaryPrimitives.ReadInt32LittleEndian(bytes[8..]) != 0
        };
        var trackCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[12..]);
        var keyCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[16..]);
        var names = bytes[(CookedHeaderBytes + (keyCount * CookedKeyBytes))..];
        var keys = ArrayFrozen.Create<AnimationKey>(Memory.Allocator, keyCount);
        for (var i = 0; i < keyCount; i++)
        {
            keys[i] = ReadKey(bytes.Slice(CookedHeaderBytes + (i * CookedKeyBytes), CookedKeyBytes));
        }

        var check = CheckClip(options, keys.AsSpan(), trackCount);
        if (check.IsError)
        {
            keys.Destroy();
            return check.Error;
        }

        clip.Tracks = CreateTracks(keys.AsSpan(), trackCount, names);
        clip.Keys = keys;
        clip.Names = CreateCopy(names);
        clip.Path = CreateCopy(path);
        clip.CookedHash = FileHash.Create(bytes);
        clip.RawHash = ReadRawHash(bytes);
        clip.DurationSeconds = options.DurationSeconds;
        clip.IsLooping = options.IsLooping;
        return Result.Success;
    }

    private static Result CheckClip(
        in AnimationClipOptions options,
        ReadOnlySpan<AnimationKey> keys,
        int trackCount)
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

        if (!keys.IsEmpty && keys[^1].Track >= trackCount)
        {
            return Error.Create(ErrorCode.OutOfRange, "An animation clip's last key is on track {0}, but the clip has {1} tracks."u8, keys[^1].Track, trackCount);
        }

        return Result.Success;
    }

    private static ArrayFrozen<AnimationTrackState> CreateTracks(
        ReadOnlySpan<AnimationKey> keys,
        int trackCount,
        ReadOnlySpan<byte> names)
    {
        var tracks = ArrayFrozen.Create<AnimationTrackState>(Memory.Allocator, trackCount);
        var keyIndex = 0;
        var nameStart = 0;
        for (var i = 0; i < trackCount; i++)
        {
            ref var track = ref tracks[i];
            track = default;
            track.FirstKey = keyIndex;
            while (keyIndex < keys.Length && keys[keyIndex].Track == i)
            {
                keyIndex++;
            }

            track.KeyCount = keyIndex - track.FirstKey;
            if (!names.IsEmpty)
            {
                track.FirstNameByte = nameStart + sizeof(int);
                track.NameBytes = BinaryPrimitives.ReadInt32LittleEndian(names[nameStart..]);
                nameStart = track.FirstNameByte + track.NameBytes;
            }
        }

        return tracks;
    }

    private static ArrayFrozen<T> CreateCopy<T>(ReadOnlySpan<T> items)
        where T : unmanaged
    {
        var copy = ArrayFrozen.Create<T>(Memory.Allocator, items.Length);
        items.CopyTo(copy.AsSpan());
        return copy;
    }

    private static ulong ReadRawHash(ReadOnlySpan<byte> cooked)
    {
        return BinaryPrimitives.ReadUInt64LittleEndian(cooked[20..]);
    }

    private static bool IsCooked(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < CookedHeaderBytes || BinaryPrimitives.ReadInt32LittleEndian(bytes) != CookedVersion)
        {
            return false;
        }

        var trackCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[12..]);
        var keyCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[16..]);
        if (trackCount < 0 || trackCount > LargestTrackCount || keyCount < 0)
        {
            return false;
        }

        var namesStart = CookedHeaderBytes + ((long)keyCount * CookedKeyBytes);
        return namesStart <= bytes.Length && HasNames(bytes[(int)namesStart..], trackCount);
    }

    private static bool HasNames(ReadOnlySpan<byte> names, int count)
    {
        var start = 0;
        for (var i = 0; i < count; i++)
        {
            if (names.Length - start < sizeof(int))
            {
                return false;
            }

            var nameBytes = BinaryPrimitives.ReadInt32LittleEndian(names[start..]);
            if (nameBytes < 0 || nameBytes > names.Length - start - sizeof(int))
            {
                return false;
            }

            start += sizeof(int) + nameBytes;
        }

        return start == names.Length;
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
}
