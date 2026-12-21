// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal static class AnimationClipRawFile
{
    private const int TextCapacity = 4096;
    private const double DegreesPerRadian = 180 / Math.PI;
    private const double SmallestDegrees = 0.0005;

    public static Result Save(in AnimationClips clips, AnimationClip clip)
    {
        var path = StringDynamic.Create(Memory.Allocator);
        var isWhole = path.Append(clips.GetPath(clip)) && path.Append(".json"u8);
        var result = isWhole ? SaveTo(path.AsUtf8(), clips, clip) : CreateMemoryError();
        path.Destroy();
        return result.IsError ? result.Error : Result.Success;
    }

    private static Result SaveTo(
        ReadOnlySpan<byte> path,
        in AnimationClips clips,
        AnimationClip clip)
    {
        var file = Files.Open(FileFolder.RawAssets, path);
        var read = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        if (read.IsError)
        {
            return read.Error;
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
            var writer = Files.Create(FileFolder.RawAssets, path);
            result = writer.Write(text.AsUtf8());
            writer.Close();
        }

        text.Destroy();
        return result.IsError ? result.Error : Result.Success;
    }

    private static Result Write(
        ReadOnlySpan<byte> raw,
        ReadOnlySpan<byte> path,
        in AnimationClips clips,
        AnimationClip clip,
        StringDynamic text)
    {
        if (!TryFindTracks(raw, out var start, out var end))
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
            isWhole &= WriteName(clips.GetTrackName(clip, track), text);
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

    private static bool WriteName(ReadOnlySpan<byte> name, StringDynamic text)
    {
        var isWhole = text.Append("\""u8);
        var rest = name;
        while (!rest.IsEmpty)
        {
            var plainBytes = 0;
            while (plainBytes < rest.Length && rest[plainBytes] >= ' ' && rest[plainBytes] != '"' && rest[plainBytes] != '\\')
            {
                plainBytes++;
            }

            isWhole &= text.Append(rest[..plainBytes]);
            rest = rest[plainBytes..];
            if (rest.IsEmpty)
            {
                break;
            }

            isWhole &= text.Append("\\u"u8) && text.Append((int)rest[0], "x4"u8);
            rest = rest[1..];
        }

        return isWhole && text.Append("\""u8);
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

    private static bool TryFindTracks(
        ReadOnlySpan<byte> raw,
        out int start,
        out int end)
    {
        start = 0;
        end = 0;
        var depth = 0;
        var lastEnd = 0;
        var i = 0;
        while (i < raw.Length)
        {
            var tokenStart = i;
            i = raw[i] == '"' ? FindStringEnd(raw, i) : i + 1;
            var token = raw[tokenStart..i];
            var next = SkipSpaces(raw, i);
            var isName = next < raw.Length && raw[next] == ':';
            if (depth == 1 && isName && token.SequenceEqual("\"tracks\""u8))
            {
                start = SkipSpaces(raw, next + 1);
                end = start < raw.Length && raw[start] == '{' ? FindObjectEnd(raw, start) : 0;
                return end > start;
            }

            depth += GetDepthChange(token[0]);
            if (depth == 0 && token[0] == '}')
            {
                start = lastEnd;
                end = lastEnd;
                return true;
            }

            lastEnd = IsSpace(token[0]) ? lastEnd : i;
        }

        return false;
    }

    private static int FindObjectEnd(ReadOnlySpan<byte> raw, int start)
    {
        var depth = 0;
        var i = start;
        while (i < raw.Length)
        {
            depth += GetDepthChange(raw[i]);
            i = raw[i] == '"' ? FindStringEnd(raw, i) : i + 1;
            if (depth == 0)
            {
                return i;
            }
        }

        return 0;
    }

    private static int FindStringEnd(ReadOnlySpan<byte> raw, int start)
    {
        var i = start + 1;
        while (i < raw.Length && raw[i] != '"')
        {
            i += raw[i] == '\\' ? 2 : 1;
        }

        return Math.Min(i + 1, raw.Length);
    }

    private static int GetDepthChange(byte character)
    {
        return character switch
        {
            (byte)'{' or (byte)'[' => 1,
            (byte)'}' or (byte)']' => -1,
            _ => 0
        };
    }

    private static int SkipSpaces(ReadOnlySpan<byte> raw, int start)
    {
        var i = start;
        while (i < raw.Length && IsSpace(raw[i]))
        {
            i++;
        }

        return i;
    }

    private static bool IsSpace(byte character)
    {
        return character is (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n';
    }

    private static Error CreateMemoryError()
    {
        return new Error(ErrorCode.OutOfMemory, "There's no memory to save an animation clip."u8);
    }
}
