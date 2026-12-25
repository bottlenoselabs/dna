// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using bottlenoselabs.Dna.Engine2D;

namespace bottlenoselabs.Assetyard;

internal static class AnimationClip2DCooker
{
    public const string CookedExtension = ".clip2d";
    public const int CookedVersion = 1;
    public const int HeaderSize = (4 * sizeof(int)) + sizeof(float) + sizeof(ulong);
    public const int KeySize = sizeof(int) + (4 * sizeof(float));
    public const int LargestTrackCount = 64;

    private const string RawExtension = ".clip2d.json";
    private const string PartsExtension = ".parts.json";
    private const float RadiansPerDegree = MathF.PI / 180;

    public static bool IsClip(string path)
    {
        return path.EndsWith(RawExtension, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsParts(string path)
    {
        return path.EndsWith(PartsExtension, StringComparison.OrdinalIgnoreCase);
    }

    public static string GetCookedPath(string clipPath)
    {
        return clipPath[..^RawExtension.Length] + CookedExtension;
    }

    public static bool IsUpToDate(string clipPath, string cookedPath)
    {
        if (!File.Exists(cookedPath) || !TryGetPartsPath(clipPath, out var partsPath) || !File.Exists(partsPath))
        {
            return false;
        }

        var cookedTime = File.GetLastWriteTimeUtc(cookedPath);
        return cookedTime >= File.GetLastWriteTimeUtc(clipPath)
            && cookedTime >= File.GetLastWriteTimeUtc(partsPath)
            && HasCookedVersion(cookedPath);
    }

    public static bool Cook(string clipPath, string cookedPath)
    {
        if (!TryReadClip(
            clipPath,
            out var durationSeconds,
            out var isLooping,
            out var parts,
            out var keys,
            out var rawHash,
            out var problem))
        {
            CookProblems.Write($"assetyard: The clip '{clipPath}' {problem}.");
            return false;
        }

        File.WriteAllBytes(cookedPath, Write(
            durationSeconds,
            isLooping,
            parts,
            keys,
            rawHash));
        return true;
    }

    private static bool HasCookedVersion(string cookedPath)
    {
        using var reader = new BinaryReader(File.OpenRead(cookedPath));
        return reader.BaseStream.Length >= HeaderSize && reader.ReadInt32() == CookedVersion;
    }

    private static byte[] Write(
        float durationSeconds,
        bool isLooping,
        List<string> parts,
        List<AnimationClip2DKey> keys,
        ulong rawHash)
    {
        var names = parts.Select(Encoding.UTF8.GetBytes).ToList();
        var namesOffset = HeaderSize + (keys.Count * KeySize);
        var bytes = new byte[namesOffset + names.Sum(name => sizeof(int) + name.Length)];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, CookedVersion);
        BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(4), durationSeconds);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(8), isLooping ? 1 : 0);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(12), parts.Count);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(16), keys.Count);
        BinaryPrimitives.WriteUInt64LittleEndian(bytes.AsSpan(20), rawHash);
        for (var index = 0; index < keys.Count; index++)
        {
            var key = keys[index];
            var cooked = bytes.AsSpan(HeaderSize + (index * KeySize), KeySize);
            BinaryPrimitives.WriteInt32LittleEndian(cooked, key.Track);
            BinaryPrimitives.WriteSingleLittleEndian(cooked[4..], key.Seconds);
            BinaryPrimitives.WriteSingleLittleEndian(cooked[8..], key.Angle);
            BinaryPrimitives.WriteSingleLittleEndian(cooked[12..], key.OffsetX);
            BinaryPrimitives.WriteSingleLittleEndian(cooked[16..], key.OffsetY);
        }

        var nameOffset = namesOffset;
        foreach (var name in names)
        {
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(nameOffset), name.Length);
            name.CopyTo(bytes, nameOffset + sizeof(int));
            nameOffset += sizeof(int) + name.Length;
        }

        return bytes;
    }

    private static bool TryGetPartsPath(string clipPath, out string partsPath)
    {
        partsPath = string.Empty;
        if (!TryParse(clipPath, out var document, out _, out _))
        {
            return false;
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object ||
                !document.RootElement.TryGetProperty("parts", out var parts) ||
                parts.ValueKind != JsonValueKind.String)
            {
                return false;
            }

            partsPath = Path.Combine(Path.GetDirectoryName(clipPath)!, parts.GetString()!);
            return true;
        }
    }

    private static bool TryReadClip(
        string clipPath,
        out float durationSeconds,
        out bool isLooping,
        out List<string> parts,
        out List<AnimationClip2DKey> keys,
        out ulong rawHash,
        out string problem)
    {
        durationSeconds = 0;
        isLooping = false;
        parts = [];
        keys = [];
        if (!TryParse(clipPath, out var document, out rawHash, out problem))
        {
            return false;
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                problem = "isn't a JSON object, such as {\"parts\": \"Character.parts.json\", \"durationSeconds\": 1, \"tracks\": {}}";
                return false;
            }

            var tracks = default(JsonElement);
            foreach (var property in root.EnumerateObject())
            {
                var isKnown = property.Name switch
                {
                    "parts" => TryReadPartsOfClip(clipPath, property.Value, parts, out problem),
                    "durationSeconds" => TryReadDuration(property.Value, out durationSeconds, out problem),
                    "isLooping" => TryReadBoolean(property.Value, out isLooping, out problem),
                    "tracks" => TryReadObject(property.Value, "tracks", out tracks, out problem),
                    _ => Unknown(property.Name, out problem)
                };
                if (!isKnown)
                {
                    return false;
                }
            }

            if (parts.Count == 0)
            {
                problem = "needs \"parts\", the parts file that names its tracks, such as \"Character.parts.json\"";
                return false;
            }

            if (durationSeconds <= 0)
            {
                problem = "needs \"durationSeconds\", how long it is, above zero";
                return false;
            }

            return tracks.ValueKind != JsonValueKind.Object || TryReadTracks(
                tracks,
                parts,
                durationSeconds,
                keys,
                out problem);
        }
    }

    private static bool TryReadTracks(
        JsonElement tracks,
        List<string> parts,
        float durationSeconds,
        List<AnimationClip2DKey> keys,
        out string problem)
    {
        problem = string.Empty;
        var trackKeys = new List<AnimationClip2DKey>[parts.Count];
        foreach (var track in tracks.EnumerateObject())
        {
            var number = parts.IndexOf(track.Name);
            if (number < 0)
            {
                problem = $"has a track \"{track.Name}\" that its parts file doesn't name: it names {string.Join(", ", parts)}";
                return false;
            }

            if (trackKeys[number] != null)
            {
                problem = $"has the track \"{track.Name}\" twice";
                return false;
            }

            trackKeys[number] = [];
            if (!TryReadKeys(
                track,
                number,
                durationSeconds,
                trackKeys[number],
                out problem))
            {
                return false;
            }
        }

        foreach (var oneTrack in trackKeys)
        {
            if (oneTrack != null)
            {
                keys.AddRange(oneTrack);
            }
        }

        return true;
    }

    private static bool TryReadKeys(
        JsonProperty track,
        int number,
        float durationSeconds,
        List<AnimationClip2DKey> keys,
        out string problem)
    {
        problem = string.Empty;
        if (track.Value.ValueKind != JsonValueKind.Array)
        {
            problem = $"has a track \"{track.Name}\" that isn't a list of keys, such as [{{\"seconds\": 0, \"angle\": 30}}]";
            return false;
        }

        foreach (var element in track.Value.EnumerateArray())
        {
            if (!TryReadKey(
                element,
                number,
                out var key,
                out problem))
            {
                problem = $"has a key in the track \"{track.Name}\" that {problem}";
                return false;
            }

            if (key.Seconds > durationSeconds)
            {
                problem = $"has a key in the track \"{track.Name}\" at {key.Seconds} seconds, after its end at {durationSeconds}";
                return false;
            }

            if (keys.Count > 0 && key.Seconds <= keys[^1].Seconds)
            {
                problem = $"has a key in the track \"{track.Name}\" at {key.Seconds} seconds, which isn't after the key before it, at {keys[^1].Seconds}";
                return false;
            }

            keys.Add(key);
        }

        return true;
    }

    private static bool TryReadKey(
        JsonElement element,
        int track,
        out AnimationClip2DKey key,
        out string problem)
    {
        key = default;
        problem = string.Empty;
        if (element.ValueKind != JsonValueKind.Object)
        {
            problem = "isn't an object, such as {\"seconds\": 0, \"angle\": 30, \"offset\": [0, 1]}";
            return false;
        }

        var seconds = float.NaN;
        var degrees = 0f;
        var offsetX = 0f;
        var offsetY = 0f;
        foreach (var property in element.EnumerateObject())
        {
            var isKnown = property.Name switch
            {
                "seconds" => TryReadNumber(property.Value, "seconds", out seconds, out problem),
                "angle" => TryReadNumber(property.Value, "angle", out degrees, out problem),
                "offset" => TryReadOffset(property.Value, out offsetX, out offsetY, out problem),
                _ => Unknown(property.Name, out problem)
            };
            if (!isKnown)
            {
                return false;
            }
        }

        if (float.IsNaN(seconds) || seconds < 0)
        {
            problem = "needs \"seconds\", when it is, from 0";
            return false;
        }

        key = new AnimationClip2DKey(
            track,
            seconds,
            degrees * RadiansPerDegree,
            offsetX,
            offsetY);
        return true;
    }

    private static bool TryReadPartsOfClip(
        string clipPath,
        JsonElement value,
        List<string> parts,
        out string problem)
    {
        problem = string.Empty;
        if (value.ValueKind != JsonValueKind.String || string.IsNullOrEmpty(value.GetString()))
        {
            problem = "has \"parts\" that isn't the name of a parts file, such as \"Character.parts.json\"";
            return false;
        }

        var partsPath = Path.Combine(Path.GetDirectoryName(clipPath)!, value.GetString()!);
        if (!IsParts(partsPath) || !File.Exists(partsPath))
        {
            problem = $"needs the parts file '{value.GetString()}' beside it, a file whose name ends with {PartsExtension}";
            return false;
        }

        if (!TryReadParts(partsPath, parts, out var partsProblem))
        {
            problem = $"has the parts file '{partsPath}', which {partsProblem}";
            return false;
        }

        return true;
    }

    private static bool TryReadParts(
        string partsPath,
        List<string> parts,
        out string problem)
    {
        if (!TryParse(partsPath, out var document, out _, out problem))
        {
            return false;
        }

        using (document)
        {
            var root = document.RootElement;
            const string Example = "such as {\"parts\": [\"Body\", \"Head\"]}";
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("parts", out var names) ||
                names.ValueKind != JsonValueKind.Array)
            {
                problem = $"needs \"parts\", a list of the parts' names, {Example}";
                return false;
            }

            foreach (var name in names.EnumerateArray())
            {
                if (name.ValueKind != JsonValueKind.String || string.IsNullOrEmpty(name.GetString()))
                {
                    problem = $"has a part that isn't a name, {Example}";
                    return false;
                }

                if (parts.Contains(name.GetString()!))
                {
                    problem = $"has the part \"{name.GetString()}\" twice";
                    return false;
                }

                parts.Add(name.GetString()!);
            }

            if (parts.Count is 0 or > LargestTrackCount)
            {
                problem = $"has {parts.Count} parts, and a clip has from 1 to {LargestTrackCount}";
                parts.Clear();
                return false;
            }

            return true;
        }
    }

    private static bool TryReadDuration(
        JsonElement value,
        out float durationSeconds,
        out string problem)
    {
        if (!TryReadNumber(value, "durationSeconds", out durationSeconds, out problem))
        {
            return false;
        }

        if (durationSeconds <= 0)
        {
            problem = $"has \"durationSeconds\" of {durationSeconds}, and it needs to be above zero";
            return false;
        }

        return true;
    }

    private static bool TryReadOffset(
        JsonElement value,
        out float offsetX,
        out float offsetY,
        out string problem)
    {
        offsetX = 0;
        offsetY = 0;
        problem = "has an \"offset\" that isn't two numbers, such as [0, 1]";
        if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() != 2)
        {
            return false;
        }

        if (!value[0].TryGetSingle(out offsetX) || !value[1].TryGetSingle(out offsetY) || !float.IsFinite(offsetX) || !float.IsFinite(offsetY))
        {
            return false;
        }

        problem = string.Empty;
        return true;
    }

    private static bool TryReadNumber(
        JsonElement value,
        string name,
        out float number,
        out string problem)
    {
        problem = string.Empty;
        number = 0;
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetSingle(out number) || !float.IsFinite(number))
        {
            problem = $"has \"{name}\" that isn't a number";
            return false;
        }

        return true;
    }

    private static bool TryReadBoolean(
        JsonElement value,
        out bool boolean,
        out string problem)
    {
        problem = string.Empty;
        boolean = value.ValueKind == JsonValueKind.True;
        if (value.ValueKind is not JsonValueKind.True and not JsonValueKind.False)
        {
            problem = "has \"isLooping\" that isn't true or false";
            return false;
        }

        return true;
    }

    private static bool TryReadObject(
        JsonElement value,
        string name,
        out JsonElement element,
        out string problem)
    {
        problem = string.Empty;
        element = value;
        if (value.ValueKind != JsonValueKind.Object)
        {
            problem = $"has \"{name}\" that isn't an object, such as {{\"Body\": [{{\"seconds\": 0, \"angle\": 30}}]}}";
            return false;
        }

        return true;
    }

    private static bool Unknown(string name, out string problem)
    {
        problem = $"has \"{name}\", which it can't have";
        return false;
    }

    private static bool TryParse(
        string path,
        out JsonDocument document,
        out ulong rawHash,
        out string problem)
    {
        problem = string.Empty;
        var raw = File.ReadAllBytes(path);
        rawHash = FileHash.Create(raw);
        try
        {
            using var reader = new StreamReader(new MemoryStream(raw), Encoding.UTF8);
            document = JsonDocument.Parse(reader.ReadToEnd());
            return true;
        }
        catch (JsonException exception)
        {
            document = null!;
            problem = $"isn't JSON: {exception.Message}";
            return false;
        }
    }
}
