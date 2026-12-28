// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Editor;

internal static class AnimationClipRawFile
{
    private const int TextCapacity = 4096;
    private const double DegreesPerRadian = 180 / Math.PI;
    private const double SmallestDegrees = 0.0005;

    public static Result Save(in AnimationClips clips, AnimationClip clip)
    {
        return Save(clips, clip, false);
    }

    public static Result SaveOver(in AnimationClips clips, AnimationClip clip)
    {
        return Save(clips, clip, true);
    }

    private static Result Save(
        in AnimationClips clips,
        AnimationClip clip,
        bool isReplacingChanges)
    {
        if (!clips.Has(clip) || clips.GetPath(clip).IsEmpty)
        {
            return new Error(ErrorCode.FileMissing, "An animation clip that wasn't added from a file has no raw file to save to."u8);
        }

        if (Game.IsReplaying)
        {
            clips.SetSaved(clip, clips.GetRawHash(clip));
            return Result.Success;
        }

        var path = StringDynamic.Create(Memory.Allocator);
        var isWhole = path.Append(clips.GetPath(clip)) && path.Append(".json"u8);
        var result = isWhole ? SaveTo(path.AsUtf8(), clips, clip, isReplacingChanges) : CreateMemoryError();
        path.Destroy();
        if (result.IsError)
        {
            return result.Error;
        }

        clips.SetSaved(clip, result.Value);
        return Result.Success;
    }

    private static Result<ulong> SaveTo(
        ReadOnlySpan<byte> path,
        in AnimationClips clips,
        AnimationClip clip,
        bool isReplacingChanges)
    {
        var file = Files.Open(FileFolder.RawAssets, path);
        var read = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        if (read.IsError)
        {
            return read.Error;
        }

        if (!isReplacingChanges && FileHash.Create(block.Bytes) != clips.GetRawHash(clip))
        {
            Memory.Allocator.Free(block);
            return Error.Create(ErrorCode.FileChanged, "The raw animation clip '{0}' changed since the game read it, so it wasn't saved."u8, path);
        }

        var text = StringDynamic.Create(Memory.Allocator, TextCapacity);
        var result = Write(
            block.Bytes,
            path,
            clips,
            clip,
            text);
        Memory.Allocator.Free(block);
        if (!result.IsError)
        {
            result = Files.Replace(FileFolder.RawAssets, path, text.AsUtf8());
        }

        var hash = FileHash.Create(text.AsUtf8());
        text.Destroy();
        return result.IsError ? result.Error : new Result<ulong>(hash);
    }

    private static Result Write(
        ReadOnlySpan<byte> raw,
        ReadOnlySpan<byte> path,
        in AnimationClips clips,
        AnimationClip clip,
        StringDynamic text)
    {
        var areTracksFound = RawJson.TryFindProperty(
            raw,
            "\"tracks\""u8,
            (byte)'{',
            out var start,
            out var end);
        if (!areTracksFound)
        {
            return Error.Create(ErrorCode.FileDamaged, "The raw animation clip '{0}' isn't a JSON object with its tracks in an object, so it wasn't saved."u8, path);
        }

        var newLine = raw.IndexOf("\r\n"u8) >= 0 ? "\r\n"u8 : "\n"u8;
        var isWhole = text.Append(raw[..start]);
        if (start == end)
        {
            isWhole &= text.Append(","u8) && text.Append(newLine) && text.Append("  \"tracks\": "u8);
        }

        isWhole &= WriteTracks(
            clips,
            clip,
            newLine,
            text);
        isWhole &= text.Append(raw[end..]);
        return isWhole ? Result.Success : CreateMemoryError();
    }

    private static bool WriteTracks(
        in AnimationClips clips,
        AnimationClip clip,
        ReadOnlySpan<byte> newLine,
        StringDynamic text)
    {
        var isWhole = text.Append("{"u8);
        var isFirst = true;
        var trackCount = clips.GetTrackCount(clip);
        for (var track = 0; track < trackCount; track++)
        {
            var keys = clips.GetKeys(clip, track);
            if (keys.IsEmpty)
            {
                continue;
            }

            isWhole &= isFirst || text.Append(","u8);
            isWhole &= text.Append(newLine) && text.Append("    "u8);
            isWhole &= RawJson.WriteText(clips.GetTrackName(clip, track), text);
            isWhole &= text.Append(": ["u8);
            isWhole &= WriteKeys(keys, newLine, text);
            isWhole &= text.Append(newLine) && text.Append("    ]"u8);
            isFirst = false;
        }

        if (!isFirst)
        {
            isWhole &= text.Append(newLine) && text.Append("  "u8);
        }

        return isWhole && text.Append("}"u8);
    }

    private static bool WriteKeys(
        ReadOnlySpan<AnimationKey> keys,
        ReadOnlySpan<byte> newLine,
        StringDynamic text)
    {
        var isWhole = true;
        for (var i = 0; i < keys.Length; i++)
        {
            ref readonly var key = ref keys[i];
            isWhole &= i == 0 || text.Append(","u8);
            isWhole &= text.Append(newLine) && text.Append("      { \"seconds\": "u8) && text.Append(key.Seconds);
            var degrees = key.Angle * DegreesPerRadian;
            if (Math.Abs(degrees) >= SmallestDegrees)
            {
                isWhole &= text.Append(", \"angle\": "u8) && text.Append(degrees, "0.###"u8);
            }

            if (key.Offset != Vector2.Zero)
            {
                isWhole &= text.Append(", \"offset\": ["u8) && text.Append(key.Offset.X);
                isWhole &= text.Append(", "u8) && text.Append(key.Offset.Y) && text.Append("]"u8);
            }

            isWhole &= text.Append(" }"u8);
        }

        return isWhole;
    }

    private static Error CreateMemoryError()
    {
        return new Error(ErrorCode.OutOfMemory, "There's no memory to save an animation clip."u8);
    }
}
