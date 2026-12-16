// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class GameCommandLineTests
{
    [Fact]
    public void NothingIsChangedByAnEmptyCommandLine()
    {
        var result = GameCommandLine.Read(default, out var commandLine);

        Assert.False(result.IsError);
        Assert.False(commandLine.IsWithoutWindow);
        Assert.False(commandLine.HasFrameTime);
        Assert.False(commandLine.HasFrameCount);
    }

    [Theory]
    [InlineData("--frames 600 --frame-time 0.5 --no-window")]
    [InlineData("--no-window --frame-time=0.5 --frames=600")]
    [InlineData("--level 3 --frames 600 x --frame-time 0.50 --no-window")]
    public void TheCommandLineChoosesTheFramesAndTheWindow(string arguments)
    {
        var result = GameCommandLine.Read(ToArguments(arguments.Split(' ')), out var commandLine);

        Assert.False(result.IsError);
        Assert.True(commandLine.IsWithoutWindow);
        Assert.True(commandLine.HasFrameCount);
        Assert.Equal(600, commandLine.FrameCount);
        Assert.True(commandLine.HasFrameTime);
        Assert.Equal(TimeSpan.FromSeconds(0.5), commandLine.FrameTime);
    }

    [Fact]
    public void TheCommandLineChoosesFilesToRecordAndReplayInput()
    {
        var result = GameCommandLine.Read(ToArguments("--record", "out.txt", "--replay=in put.txt"), out var commandLine);

        Assert.False(result.IsError);
        Assert.Equal("out.txt", Encoding.UTF8.GetString(commandLine.RecordInput));
        Assert.Equal("in put.txt", Encoding.UTF8.GetString(commandLine.ReplayInput));
    }

    [Fact]
    public void TheCommandLineChoosesAFolderForPictures()
    {
        var result = GameCommandLine.Read(ToArguments("--pictures", "out/pictures", "--picture-every=60"), out var commandLine);

        Assert.False(result.IsError);
        Assert.Equal("out/pictures", Encoding.UTF8.GetString(commandLine.PictureFolder));
        Assert.True(commandLine.HasPictureInterval);
        Assert.Equal(60, commandLine.PictureInterval);
    }

    [Theory]
    [InlineData("0.0166667", 166667)]
    [InlineData(".25", 2500000)]
    [InlineData("2", 20000000)]
    [InlineData("1.", 10000000)]
    [InlineData("0", 0)]
    [InlineData("0.123456789", 1234567)]
    public void AFrameTimeIsANumberOfSeconds(string value, long ticks)
    {
        var result = GameCommandLine.Read(ToArguments("--frame-time", value), out var commandLine);

        Assert.False(result.IsError);
        Assert.Equal(ticks, commandLine.FrameTime.Ticks);
    }

    [Theory]
    [InlineData("--frames")]
    [InlineData("--frames", "")]
    [InlineData("--frames", "-1")]
    [InlineData("--frames", "+1")]
    [InlineData("--frames", "ten")]
    [InlineData("--frames", "1.5")]
    [InlineData("--frames", "99999999999999999999")]
    [InlineData("--frames=")]
    [InlineData("--frame-time")]
    [InlineData("--frame-time", ".")]
    [InlineData("--frame-time", "-0.5")]
    [InlineData("--frame-time", "1e3")]
    [InlineData("--frame-time", "1.2.3")]
    [InlineData("--frame-time", "99999999999999")]
    [InlineData("--record")]
    [InlineData("--record=")]
    [InlineData("--replay", "")]
    [InlineData("--pictures")]
    [InlineData("--pictures=")]
    [InlineData("--picture-every", "0")]
    [InlineData("--picture-every", "-60")]
    [InlineData("--picture-every", "often")]
    public void AValueThatIsntANumberIsAnError(params string[] arguments)
    {
        var result = GameCommandLine.Read(ToArguments(arguments), out _);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.NotParsed, result.Error.Code);
    }

    private static byte[] ToArguments(params string[] arguments)
    {
        return Encoding.UTF8.GetBytes(string.Concat(arguments.Select(static argument => argument + "\0")));
    }
}
