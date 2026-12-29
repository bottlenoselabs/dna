// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text.Json;

namespace bottlenoselabs.Assetyard;

internal static class MusicRecipe
{
    public const string Extension = ".music.json";
    public const int MaximumTrackCount = 16;
    public const float LongestSeconds = 600;

    private const float SlowestBeatsPerMinute = 30;
    private const float FastestBeatsPerMinute = 300;
    private const int SemitonesPerOctave = 12;
    private const int OctaveOfC4 = 4;
    private const int SecondsPerMinute = 60;
    private const string NoteExample = "such as [1.5, \"C4\"], [0, \"F#3\"] or [2, \"Bb4\"]";

    public static bool TryRead(
        string json,
        out Music music,
        out string problem)
    {
        music = default;
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException exception)
        {
            problem = $"isn't JSON: {exception.Message}";
            return false;
        }

        using (document)
        {
            return TryReadMusic(document.RootElement, out music, out problem);
        }
    }

    private static bool TryReadMusic(
        JsonElement root,
        out Music music,
        out string problem)
    {
        music = default;
        if (!HasOnly(root, ["beatsPerMinute", "beats", "tracks"], out problem))
        {
            return false;
        }

        if (!root.TryGetProperty("beatsPerMinute", out var speed)
            || !TryReadNumber(speed, out var beatsPerMinute)
            || beatsPerMinute is < SlowestBeatsPerMinute or > FastestBeatsPerMinute)
        {
            problem = $"needs \"beatsPerMinute\", a number from {SlowestBeatsPerMinute} to {FastestBeatsPerMinute}";
            return false;
        }

        var mostBeats = (int)(LongestSeconds * beatsPerMinute / SecondsPerMinute);
        if (!root.TryGetProperty("beats", out var beats) || !TryReadCount(beats, mostBeats, out var beatCount))
        {
            problem = $"needs \"beats\", how long it is: a whole number from 1 to {mostBeats}, which is {LongestSeconds} seconds";
            return false;
        }

        if (!root.TryGetProperty("tracks", out var elements)
            || elements.ValueKind != JsonValueKind.Array
            || elements.GetArrayLength() is 0 or > MaximumTrackCount)
        {
            problem = $"needs \"tracks\", a list of 1 to {MaximumTrackCount}";
            return false;
        }

        var tracks = new List<MusicTrack>();
        foreach (var element in elements.EnumerateArray())
        {
            if (!TryReadTrack(element, beatCount, out var track, out problem))
            {
                problem = $"has a track {tracks.Count + 1} that {problem}";
                return false;
            }

            tracks.Add(track);
        }

        music = new Music
        {
            BeatsPerMinute = beatsPerMinute,
            BeatCount = beatCount,
            Tracks = tracks
        };
        return true;
    }

    private static bool TryReadTrack(
        JsonElement element,
        int musicBeatCount,
        out MusicTrack track,
        out string problem)
    {
        track = default;
        if (!HasOnly(element, ["layers", "beats", "notes"], out problem))
        {
            return false;
        }

        _ = element.TryGetProperty("layers", out var layerElements);
        if (!SoundRecipe.TryReadLayers(layerElements, out var layers, out problem))
        {
            return false;
        }

        var beatCount = musicBeatCount;
        if (element.TryGetProperty("beats", out var beats)
            && (!TryReadCount(beats, musicBeatCount, out beatCount) || musicBeatCount % beatCount != 0))
        {
            problem = $"has \"beats\" that the music's {musicBeatCount} can't be divided by";
            return false;
        }

        if (!element.TryGetProperty("notes", out var noteElements)
            || noteElements.ValueKind != JsonValueKind.Array
            || noteElements.GetArrayLength() == 0)
        {
            problem = $"needs \"notes\", a list of beats and pitches, {NoteExample}";
            return false;
        }

        var notes = new List<MusicNote>();
        foreach (var noteElement in noteElements.EnumerateArray())
        {
            if (!TryReadNote(noteElement, beatCount, out var note) || !IsHeard(layers, note))
            {
                problem = $"has a note {notes.Count + 1} that isn't a beat from 0 to before {beatCount} and a pitch that keeps its layers from {SoundRecipe.LowestHertz} to {SoundRecipe.HighestHertz} hertz, {NoteExample}";
                return false;
            }

            notes.Add(note);
        }

        track = new MusicTrack
        {
            Layers = layers,
            BeatCount = beatCount,
            Notes = notes
        };
        return true;
    }

    private static bool TryReadNote(
        JsonElement element,
        int beatCount,
        out MusicNote note)
    {
        note = default;
        return element.ValueKind == JsonValueKind.Array
            && element.GetArrayLength() == 2
            && TryReadNumber(element[0], out note.Beat)
            && note.Beat >= 0
            && note.Beat < beatCount
            && element[1].ValueKind == JsonValueKind.String
            && TryReadPitch(element[1].GetString()!, out note.SemitonesFromC4);
    }

    private static bool TryReadPitch(string pitch, out int semitonesFromC4)
    {
        semitonesFromC4 = 0;
        if (pitch.Length is < 2 or > 3 || !char.IsAsciiDigit(pitch[^1]))
        {
            return false;
        }

        var semitonesFromC = pitch[0] switch
        {
            'C' => 0,
            'D' => 2,
            'E' => 4,
            'F' => 5,
            'G' => 7,
            'A' => 9,
            'B' => 11,
            _ => -1
        };
        if (semitonesFromC < 0 || (pitch.Length == 3 && pitch[1] is not ('#' or 'b')))
        {
            return false;
        }

        var octave = pitch[^1] - '0';
        semitonesFromC4 = ((octave - OctaveOfC4) * SemitonesPerOctave) + semitonesFromC;
        if (pitch.Length == 3)
        {
            semitonesFromC4 += pitch[1] == '#' ? 1 : -1;
        }

        return true;
    }

    private static bool IsHeard(List<SoundLayer> layers, in MusicNote note)
    {
        var ratio = MusicMaker.GetPitchRatio(note.SemitonesFromC4);
        return layers.TrueForAll(layer => IsHeard(layer.StartHertz * ratio) && IsHeard(layer.EndHertz * ratio));
    }

    private static bool IsHeard(float hertz)
    {
        return hertz is >= SoundRecipe.LowestHertz and <= SoundRecipe.HighestHertz;
    }

    private static bool TryReadNumber(JsonElement element, out float number)
    {
        number = 0;
        return element.ValueKind == JsonValueKind.Number && element.TryGetSingle(out number);
    }

    private static bool TryReadCount(
        JsonElement element,
        int most,
        out int count)
    {
        count = 0;
        return element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out count) && count >= 1 && count <= most;
    }

    private static bool HasOnly(
        JsonElement element,
        string[] names,
        out string problem)
    {
        problem = "isn't an object";
        if (element.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        foreach (var property in element.EnumerateObject())
        {
            if (!names.Contains(property.Name, StringComparer.Ordinal))
            {
                problem = $"has \"{property.Name}\", which it can't have";
                return false;
            }
        }

        problem = string.Empty;
        return true;
    }
}
