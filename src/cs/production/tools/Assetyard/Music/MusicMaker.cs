// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Assetyard;

internal static class MusicMaker
{
    private const double SemitonesPerOctave = 12;
    private const double SecondsPerMinute = 60;

    public static bool TryMake(
        in Music music,
        out RawSound sound,
        out string problem)
    {
        var samplesPerBeat = WavReader.SamplesPerSecond * SecondsPerMinute / music.BeatsPerMinute;
        var mix = new float[(int)Math.Round(music.BeatCount * samplesPerBeat)];
        foreach (var track in music.Tracks)
        {
            var notesByPitch = new Dictionary<int, float[]>();
            foreach (var note in track.Notes)
            {
                if (!notesByPitch.TryGetValue(note.SemitonesFromC4, out var samples))
                {
                    samples = SoundMaker.Mix(ShiftPitch(track.Layers, note.SemitonesFromC4));
                    notesByPitch.Add(note.SemitonesFromC4, samples);
                }

                for (var firstBeat = 0; firstBeat < music.BeatCount; firstBeat += track.BeatCount)
                {
                    var start = (int)Math.Round((firstBeat + note.Beat) * samplesPerBeat);
                    AddAround(samples, start, mix);
                }
            }
        }

        return SoundMaker.TryConvert(
            mix,
            "tracks",
            out sound,
            out problem);
    }

    public static float GetPitchRatio(int semitones)
    {
        return (float)Math.Pow(2, semitones / SemitonesPerOctave);
    }

    private static List<SoundLayer> ShiftPitch(List<SoundLayer> layers, int semitones)
    {
        var ratio = GetPitchRatio(semitones);
        var shifted = new List<SoundLayer>(layers);
        foreach (ref var layer in CollectionsMarshal.AsSpan(shifted))
        {
            layer.StartHertz *= ratio;
            layer.EndHertz *= ratio;
        }

        return shifted;
    }

    private static void AddAround(
        float[] samples,
        int start,
        float[] loop)
    {
        for (var index = 0; index < samples.Length; index++)
        {
            loop[(start + index) % loop.Length] += samples[index];
        }
    }
}
