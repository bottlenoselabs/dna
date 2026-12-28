// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard.Tests;

public sealed class WavReaderTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void WhenASoundIsRead_ThenItHasItsChannelsAndItsSamples(ushort channelCount)
    {
        var wav = WavWriter.Write(("fmt ", WavWriter.CreateFormat(channelCount)), ("data", [1, 2, 3, 4]));

        Assert.True(WavReader.TryRead(wav, out var sound, out _));

        Assert.Equal(channelCount, sound.ChannelCount);
        Assert.Equal([1, 2, 3, 4], sound.Samples);
    }

    [Fact]
    public void GivenOtherChunksOfAnOddLength_WhenASoundIsRead_ThenTheyAreSkipped()
    {
        var wav = WavWriter.Write(
            ("LIST", [9, 9, 9]),
            ("fmt ", [.. WavWriter.CreateFormat(1), 0, 0]),
            ("fact", [9]),
            ("data", [1, 2]),
            ("LIST", [9]));

        Assert.True(WavReader.TryRead(wav, out var sound, out _));

        Assert.Equal([1, 2], sound.Samples);
    }

    [Fact]
    public void WhenAFileThatEndsEarlyIsRead_ThenTheProblemIsThatItIsCutShort()
    {
        var wav = WavWriter.Write(("fmt ", WavWriter.CreateFormat(2)), ("data", [1, 2, 3, 4]));
        for (var length = 12; length < wav.Length; length++)
        {
            Assert.False(WavReader.TryRead(wav.AsSpan(0, length), out _, out var problem));
            Assert.Equal("is cut short", problem);
        }
    }

    [Fact]
    public void WhenAFileThatIsNotASoundIsRead_ThenTheProblemIsThatItIsNotAWav()
    {
        AssertProblem("isn't a WAV", []);
        AssertProblem("isn't a WAV", "Not a sound at all."u8.ToArray());
        AssertProblem("isn't a WAV", "RIFF\0\0\0\0AVI "u8.ToArray());
    }

    [Theory]
    [InlineData(1, 48_000, 24, 1, "16-bit")]
    [InlineData(1, 48_000, 16, 3, "16-bit")]
    [InlineData(1, 44_100, 16, 1, "44100")]
    [InlineData(0, 48_000, 16, 1, "0 channels")]
    [InlineData(6, 48_000, 16, 1, "6 channels")]
    public void WhenASoundOfAnotherFormatIsRead_ThenTheProblemSaysSo(
        ushort channelCount,
        uint samplesPerSecond,
        ushort bitsPerSample,
        ushort numbers,
        string expected)
    {
        var format = WavWriter.CreateFormat(
            channelCount,
            samplesPerSecond,
            bitsPerSample,
            numbers);

        AssertProblem(expected, WavWriter.Write(("fmt ", format), ("data", [1, 2])));
    }

    [Fact]
    public void WhenASoundWithoutItsPartsIsRead_ThenTheProblemSaysWhatIsMissing()
    {
        AssertProblem("before their format", WavWriter.Write(("data", [1, 2])));
        AssertProblem("no samples", WavWriter.Write(("fmt ", WavWriter.CreateFormat(1)), ("data", [])));
        AssertProblem("cut short", WavWriter.Write(("fmt ", [1, 0]), ("data", [1, 2])));
        AssertProblem("cut short", WavWriter.Write(("fmt ", WavWriter.CreateFormat(2)), ("data", [1, 2])));
    }

    private static void AssertProblem(string expected, byte[] wav)
    {
        Assert.False(WavReader.TryRead(wav, out _, out var problem));
        Assert.Contains(expected, problem, StringComparison.Ordinal);
    }
}
