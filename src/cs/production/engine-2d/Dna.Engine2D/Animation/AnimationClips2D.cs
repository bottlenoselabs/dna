// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public struct AnimationClips2D
{
    public const int LargestTrackCount = 64;

    private ArrayDynamic<AnimationClipState> _clips;
    private ArrayDynamic<AnimationTrackState> _tracks;
    private ArrayDynamic<AnimationKey2D> _keys;

    public readonly bool IsAlive => _clips.IsAlive;

    public readonly int Count => IsAlive ? _clips.Count : 0;

    public static AnimationClips2D Create()
    {
        return new AnimationClips2D
        {
            _clips = ArrayDynamic.Create<AnimationClipState>(Memory.Allocator),
            _tracks = ArrayDynamic.Create<AnimationTrackState>(Memory.Allocator),
            _keys = ArrayDynamic.Create<AnimationKey2D>(Memory.Allocator)
        };
    }

    public readonly Result<AnimationClip2D> Add(in AnimationClipOptions2D options, ReadOnlySpan<AnimationKey2D> keys)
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

        return new AnimationClip2D(_clips.Count);
    }

    public void Destroy()
    {
        _clips.Destroy();
        _tracks.Destroy();
        _keys.Destroy();
        this = default;
    }

    internal readonly float GetDurationSeconds(AnimationClip2D clip)
    {
        return _clips[clip.Number - 1].DurationSeconds;
    }

    internal readonly bool IsLooping(AnimationClip2D clip)
    {
        return _clips[clip.Number - 1].IsLooping;
    }

    internal readonly bool Has(AnimationClip2D clip)
    {
        return !clip.IsNone && clip.Number <= Count;
    }

    internal readonly void GetPose(
        AnimationClip2D clip,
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

    private static bool IsInOrder(in AnimationKey2D previous, in AnimationKey2D key)
    {
        return previous.Track < key.Track || (previous.Track == key.Track && previous.Seconds < key.Seconds);
    }

    private static void GetPoseBetweenKeys(
        ReadOnlySpan<AnimationKey2D> keys,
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
        in AnimationKey2D from,
        in AnimationKey2D to,
        float fraction,
        out float angle,
        out Vector2 offset)
    {
        angle = from.Angle + ((to.Angle - from.Angle) * fraction);
        offset = Vector2.Lerp(from.Offset, to.Offset, fraction);
    }

    private readonly bool AddTracks(ReadOnlySpan<AnimationKey2D> keys, int trackCount)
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
