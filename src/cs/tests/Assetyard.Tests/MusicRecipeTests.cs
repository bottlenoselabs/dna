// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Assetyard.Tests;

public sealed class MusicRecipeTests
{
    private const int SamplesPerBeat = WavReader.SamplesPerSecond / 2;
    private const string Layers = """
        "layers": [{ "wave": "square", "startHertz": 262, "seconds": 0.1, "volume": 0.4 }]
        """;

    [Fact]
    public void WhenMusicIsMade_ThenItIsAsLongAsItsBeats()
    {
        var samples = Make(4, "\"notes\": [[0, \"C4\"]]");

        Assert.Equal(4 * SamplesPerBeat, samples.Length);
    }

    [Fact]
    public void WhenANoteIsLater_ThenItIsSilentUntilItsBeat()
    {
        var samples = Make(2, "\"notes\": [[1.5, \"C4\"]]");

        var start = SamplesPerBeat * 3 / 2;
        Assert.All(samples[..start], static sample => Assert.Equal(0, sample));
        Assert.NotEqual(0, samples[start + 1]);
    }

    [Fact]
    public void GivenATrackShorterThanTheMusic_WhenItIsMade_ThenTheTrackRepeats()
    {
        var samples = Make(4, "\"beats\": 2, \"notes\": [[0, \"C4\"], [0.5, \"E4\"]]");

        Assert.Equal(samples[..(2 * SamplesPerBeat)], samples[(2 * SamplesPerBeat)..]);
        Assert.Contains(samples, static sample => sample != 0);
    }

    [Fact]
    public void GivenANoteThatRingsPastTheEnd_WhenItIsMade_ThenItGoesOnAtTheStart()
    {
        var early = Make(1, "\"notes\": [[0, \"C4\"]]");

        var late = Make(1, "\"notes\": [[0.9, \"C4\"]]");

        var start = SamplesPerBeat * 9 / 10;
        var beforeEnd = SamplesPerBeat - start;
        Assert.Equal(early[..beforeEnd], late[start..]);
        Assert.Equal(early[beforeEnd..], late[..start]);
    }

    [Theory]
    [InlineData("C4", 1)]
    [InlineData("C5", 2)]
    [InlineData("C3", 0.5)]
    [InlineData("A4", 1.6818)]
    [InlineData("F#4", 1.4142)]
    [InlineData("Gb4", 1.4142)]
    [InlineData("B3", 0.9439)]
    public void WhenANoteHasAPitch_ThenItsLayersAreShiftedFromC4(string pitch, double expected)
    {
        var json = Music(1, $"\"notes\": [[0, \"{pitch}\"]]");

        Assert.True(MusicRecipe.TryRead(json, out var music, out var problem), problem);

        Assert.Equal(expected, MusicMaker.GetPitchRatio(music.Tracks[0].Notes[0].SemitonesFromC4), 0.0001);
    }

    [Fact]
    public void WhenANoteIsAnOctaveHigher_ThenItHasTwiceTheCycles()
    {
        var low = CountCrossings(Make(1, "\"notes\": [[0, \"C4\"]]"));
        var high = CountCrossings(Make(1, "\"notes\": [[0, \"C5\"]]"));

        Assert.InRange((float)high / low, 1.9f, 2.1f);
    }

    [Fact]
    public void GivenATrackWithTwoPitches_WhenItIsMade_ThenEachNoteHasItsOwn()
    {
        var high = Make(1, "\"notes\": [[0.5, \"C5\"]]");

        var both = Make(1, "\"notes\": [[0, \"C4\"], [0.5, \"C5\"]]");

        Assert.Equal(high[(SamplesPerBeat / 2)..], both[(SamplesPerBeat / 2)..]);
        Assert.NotEqual(high[..(SamplesPerBeat / 2)], both[..(SamplesPerBeat / 2)]);
    }

    [Fact]
    public void WhenTwoTracksPlayTogether_ThenTheyAreAdded()
    {
        const string Track = $"{{ {Layers}, \"notes\": [[0, \"C4\"]] }}";
        var one = Make(1, "\"notes\": [[0, \"C4\"]]");

        var two = Make($"{{ \"beatsPerMinute\": 120, \"beats\": 1, \"tracks\": [{Track}, {Track}] }}");

        Assert.All(Enumerable.Range(0, one.Length), index => Assert.InRange(two[index] - (2 * one[index]), -1, 1));
    }

    [Fact]
    public void GivenNotesThatAreTooLoudTogether_WhenTheyAreMade_ThenTheProblemSaysHowLoud()
    {
        Assert.True(MusicRecipe.TryRead(Music(1, "\"notes\": [[0, \"C4\"], [0, \"C4\"], [0, \"C4\"]]"), out var music, out _));

        Assert.False(MusicMaker.TryMake(music, out _, out var problem));

        Assert.StartsWith("is 1.1", problem, StringComparison.Ordinal);
        Assert.EndsWith("turn its tracks' volumes down", problem, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{", "isn't JSON")]
    [InlineData("[]", "isn't an object")]
    [InlineData("{ \"loop\": true }", "has \"loop\"")]
    [InlineData("{}", "needs \"beatsPerMinute\"")]
    [InlineData("{ \"beatsPerMinute\": 29 }", "from 30 to 300")]
    [InlineData("{ \"beatsPerMinute\": 301 }", "from 30 to 300")]
    [InlineData("{ \"beatsPerMinute\": 120 }", "needs \"beats\"")]
    [InlineData("{ \"beatsPerMinute\": 120, \"beats\": 0 }", "from 1 to 1200")]
    [InlineData("{ \"beatsPerMinute\": 120, \"beats\": 1.5 }", "from 1 to 1200")]
    [InlineData("{ \"beatsPerMinute\": 120, \"beats\": 1201 }", "from 1 to 1200")]
    [InlineData("{ \"beatsPerMinute\": 120, \"beats\": 4 }", "needs \"tracks\"")]
    [InlineData("{ \"beatsPerMinute\": 120, \"beats\": 4, \"tracks\": [] }", "needs \"tracks\"")]
    [InlineData("{ \"beatsPerMinute\": 120, \"beats\": 4, \"tracks\": [1] }", "has a track 1 that isn't an object")]
    [InlineData("{ \"beatsPerMinute\": 120, \"beats\": 4, \"tracks\": [{}] }", "has a track 1 that needs \"layers\"")]
    [InlineData("{ \"beatsPerMinute\": 120, \"beats\": 4, \"tracks\": [{ \"pitch\": 1 }] }", "has a track 1 that has \"pitch\"")]
    public void WhenMusicIsWrong_ThenTheProblemSaysWhat(string json, string expected)
    {
        Assert.False(MusicRecipe.TryRead(json, out _, out var problem));

        Assert.Contains(expected, problem, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"beats\": 4", "needs \"notes\"")]
    [InlineData("\"notes\": []", "needs \"notes\"")]
    [InlineData("\"beats\": 3, \"notes\": [[0, \"C4\"]]", "the music's 4 can't be divided by")]
    [InlineData("\"beats\": 8, \"notes\": [[0, \"C4\"]]", "the music's 4 can't be divided by")]
    [InlineData("\"beats\": 2, \"notes\": [[0, \"C4\"], [2, \"C4\"]]", "has a note 2 that")]
    [InlineData("\"notes\": [[-1, \"C4\"]]", "has a note 1 that")]
    [InlineData("\"notes\": [[4, \"C4\"]]", "has a note 1 that")]
    [InlineData("\"notes\": [[0]]", "has a note 1 that")]
    [InlineData("\"notes\": [[0, 4]]", "has a note 1 that")]
    [InlineData("\"notes\": [[0, \"H4\"]]", "has a note 1 that")]
    [InlineData("\"notes\": [[0, \"c4\"]]", "has a note 1 that")]
    [InlineData("\"notes\": [[0, \"C\"]]", "has a note 1 that")]
    [InlineData("\"notes\": [[0, \"Cx4\"]]", "has a note 1 that")]
    [InlineData("\"notes\": [[0, \"C#44\"]]", "has a note 1 that")]
    [InlineData("\"notes\": [[0, \"C0\"]]", "from 20 to 20000 hertz")]
    public void WhenATrackIsWrong_ThenTheProblemSaysWhat(string rest, string expected)
    {
        Assert.False(MusicRecipe.TryRead(Music(4, rest), out _, out var problem));

        Assert.Contains(expected, problem, StringComparison.Ordinal);
    }

    private static string Music(int beats, string rest)
    {
        return $"{{ \"beatsPerMinute\": 120, \"beats\": {beats}, \"tracks\": [{{ {Layers}, {rest} }}] }}";
    }

    private static short[] Make(int beats, string rest)
    {
        return Make(Music(beats, rest));
    }

    private static short[] Make(string json)
    {
        Assert.True(MusicRecipe.TryRead(json, out var music, out var problem), problem);
        Assert.True(MusicMaker.TryMake(music, out var sound, out problem), problem);
        Assert.Equal(1, sound.ChannelCount);
        var samples = new short[sound.Samples.Length / sizeof(short)];
        for (var index = 0; index < samples.Length; index++)
        {
            samples[index] = BinaryPrimitives.ReadInt16LittleEndian(sound.Samples.AsSpan(index * sizeof(short)));
        }

        return samples;
    }

    private static int CountCrossings(ReadOnlySpan<short> samples)
    {
        var count = 0;
        var previous = 0;
        foreach (var sample in samples)
        {
            count += sample * previous < 0 ? 1 : 0;
            previous = sample == 0 ? previous : sample;
        }

        return count;
    }
}
