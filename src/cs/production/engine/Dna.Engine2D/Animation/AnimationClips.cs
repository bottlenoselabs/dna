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

    private ArrayDynamic<AnimationClipState> _clips;
    private ArrayDynamic<AnimationTrackState> _tracks;
    private ArrayDynamic<AnimationKey> _keys;
    private ArrayDynamic<byte> _names;
    private ArrayDynamic<byte> _paths;
    private int _cookedCount;

    public readonly bool IsAlive => _clips.IsAlive;

    public readonly int Count => IsAlive ? _clips.Count : 0;

    public static AnimationClips Create()
    {
        return new AnimationClips
        {
            _clips = ArrayDynamic.Create<AnimationClipState>(Memory.Allocator),
            _tracks = ArrayDynamic.Create<AnimationTrackState>(Memory.Allocator),
            _keys = ArrayDynamic.Create<AnimationKey>(Memory.Allocator),
            _names = ArrayDynamic.Create<byte>(Memory.Allocator),
            _paths = ArrayDynamic.Create<byte>(Memory.Allocator)
        };
    }

    public readonly Result<AnimationClip> Add(in AnimationClipOptions options, ReadOnlySpan<AnimationKey> keys)
    {
        var trackCount = keys.IsEmpty ? 0 : keys[^1].Track + 1;
        return Add(
            options,
            keys,
            trackCount,
            default,
            default);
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
        if (!added.IsError)
        {
            KeepHashes(added.Value, block.Bytes);
        }

        Memory.Allocator.Free(block);
        if (added.IsError)
        {
            return added.Error;
        }

        return added.Value;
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
        var names = _names.AsSpan();
        for (var i = 0; i < clipState.TrackCount; i++)
        {
            ref readonly var trackState = ref _tracks[clipState.FirstTrack + i];
            if (names.Slice(trackState.FirstNameByte, trackState.NameBytes).SequenceEqual(name))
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

        ref readonly var trackState = ref _tracks[_clips[clip.Number - 1].FirstTrack + track];
        return _keys.AsSpan().Slice(trackState.FirstKey, trackState.KeyCount);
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

        var trackIndex = _clips[clip.Number - 1].FirstTrack + key.Track;
        if (!_keys.Insert(_tracks[trackIndex].FirstKey + index, key))
        {
            return new Error(ErrorCode.OutOfMemory, "There's no memory for another key in an animation clip."u8);
        }

        ChangeKeyCount(trackIndex, 1);
        _clips[clip.Number - 1].IsChanged = true;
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

        ref var changed = ref _keys[_tracks[_clips[clip.Number - 1].FirstTrack + key.Track].FirstKey + index];
        changed.Seconds = key.Seconds;
        changed.Angle = key.Angle;
        changed.Offset = key.Offset;
        _clips[clip.Number - 1].IsChanged = true;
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

        var trackIndex = _clips[clip.Number - 1].FirstTrack + track;
        _keys.RemoveAt(_tracks[trackIndex].FirstKey + index);
        ChangeKeyCount(trackIndex, -1);
        _clips[clip.Number - 1].IsChanged = true;
        return Result.Success;
    }

    public readonly Result SaveToRawFile(AnimationClip clip)
    {
        return SaveToRawFile(clip, false);
    }

    public void Destroy()
    {
        _clips.Destroy();
        _tracks.Destroy();
        _keys.Destroy();
        _names.Destroy();
        _paths.Destroy();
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
        ref readonly var clipState = ref _clips[clip.Number - 1];
        return _paths.AsSpan().Slice(clipState.FirstPathByte, clipState.PathBytes);
    }

    internal readonly int GetTrackCount(AnimationClip clip)
    {
        return _clips[clip.Number - 1].TrackCount;
    }

    internal readonly ReadOnlySpan<byte> GetTrackName(AnimationClip clip, int track)
    {
        ref readonly var trackState = ref _tracks[_clips[clip.Number - 1].FirstTrack + track];
        return _names.AsSpan().Slice(trackState.FirstNameByte, trackState.NameBytes);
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

    private static Error CreateNoKeyError(int track, int index)
    {
        return Error.Create(ErrorCode.OutOfRange, "An animation clip has no key {0} on its track {1}."u8, index, track);
    }

    private readonly bool HasTrack(AnimationClip clip, int track)
    {
        return Has(clip) && track >= 0 && track < _clips[clip.Number - 1].TrackCount;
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

    private readonly void ChangeKeyCount(int trackIndex, int change)
    {
        _tracks[trackIndex].KeyCount += change;
        for (var i = trackIndex + 1; i < _tracks.Count; i++)
        {
            _tracks[i].FirstKey += change;
        }
    }

    private readonly Result<AnimationClip> Add(
        in AnimationClipOptions options,
        ReadOnlySpan<AnimationKey> keys,
        int trackCount,
        ReadOnlySpan<byte> names,
        ReadOnlySpan<byte> path)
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

        var clip = new AnimationClipState
        {
            FirstTrack = _tracks.Count,
            FirstPathByte = _paths.Count,
            PathBytes = path.Length,
            TrackCount = trackCount,
            DurationSeconds = duration,
            IsLooping = options.IsLooping
        };
        var isAdded = _clips.Add(clip) && AddBytes(_paths, path) && AddTracks(keys, trackCount, names);
        if (!isAdded)
        {
            return new Error(ErrorCode.OutOfMemory, "There's no memory for another animation clip."u8);
        }

        return new AnimationClip(_clips.Count);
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

    private readonly void KeepHashes(AnimationClip clip, ReadOnlySpan<byte> cooked)
    {
        ref var clipState = ref _clips[clip.Number - 1];
        clipState.CookedHash = FileHash.Create(cooked);
        clipState.RawHash = ReadRawHash(cooked);
    }

    private readonly Result<AnimationClip> AddFromBytes(ReadOnlySpan<byte> path, ReadOnlySpan<byte> bytes)
    {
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
        if (keyCount == 0)
        {
            return Add(
                options,
                default,
                trackCount,
                names,
                path);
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

        var added = Add(
            options,
            keys,
            trackCount,
            names,
            path);
        Memory.Allocator.Free(block);
        if (added.IsError)
        {
            return added.Error;
        }

        return added.Value;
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

    private readonly bool AddTracks(
        ReadOnlySpan<AnimationKey> keys,
        int trackCount,
        ReadOnlySpan<byte> names)
    {
        var keyIndex = 0;
        var nameStart = 0;
        for (var track = 0; track < trackCount; track++)
        {
            var trackState = new AnimationTrackState
            {
                FirstKey = _keys.Count,
                FirstNameByte = _names.Count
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

            if (!names.IsEmpty)
            {
                trackState.NameBytes = BinaryPrimitives.ReadInt32LittleEndian(names[nameStart..]);
                var name = names.Slice(nameStart + sizeof(int), trackState.NameBytes);
                nameStart += sizeof(int) + trackState.NameBytes;
                if (!AddBytes(_names, name))
                {
                    return false;
                }
            }

            if (!_tracks.Add(trackState))
            {
                return false;
            }
        }

        return true;
    }

    private static bool AddBytes(ArrayDynamic<byte> array, ReadOnlySpan<byte> bytes)
    {
        for (var i = 0; i < bytes.Length; i++)
        {
            if (!array.Add(bytes[i]))
            {
                return false;
            }
        }

        return true;
    }
}
