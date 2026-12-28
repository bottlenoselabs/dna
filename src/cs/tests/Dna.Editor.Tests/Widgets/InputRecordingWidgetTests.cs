// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
[Collection(nameof(Checks))]
public sealed class InputRecordingWidgetTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), "dna-widgets-" + Guid.NewGuid().ToString("N") + ".txt");
    private readonly string _recordingPath = Path.Combine(Path.GetTempPath(), "dna-widgets-" + Guid.NewGuid().ToString("N") + ".txt");

    public InputRecordingWidgetTests()
    {
        TestGpu.SkipUnlessItDraws();
        Memory.Shutdown();
        LogMessages.Capture();
    }

    public void Dispose()
    {
        System.IO.File.Delete(_path);
        System.IO.File.Delete(_recordingPath);
        WidgetGame.Scale = 1;
        LogMessages.Release();
        TestMemory.InitializeShared();
    }

    [Theory]
    [InlineData("\"Back\" > \"Start\"", "Start")]
    [InlineData("\"Back\" > [0] > \"Remove\"", "Remove 0")]
    [InlineData("\"Back\" > [1] > \"Remove\"", "Remove 1")]
    public void WhenAReplayClicksAWidgetByItsNames_ThenThatWidgetIsClicked(string names, string clicked)
    {
        var exitCode = Replay($"3 MouseMoveTo {names}\n3 MouseButtonDown Left\n4 MouseButtonUp Left\n5 Time 0.01\n");

        Assert.Equal(0, exitCode);
        Assert.Equal([clicked], WidgetGame.Clicks);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAReplayChoosesAMenusItemByItsNames_ThenThatItemIsChosen()
    {
        var exitCode = Replay("""
            3 MouseMoveTo "#menu bar" > "File"
            3 MouseButtonDown Left
            4 MouseButtonUp Left
            7 MouseMoveTo "#menu bar" > "File" > "Save as"
            7 MouseButtonDown Left
            8 MouseButtonUp Left
            9 Time 0.01
            """);

        Assert.Equal(0, exitCode);
        Assert.Equal(["Save as"], WidgetGame.Clicks);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnotherScale_WhenAReplayClicksAWidget_ThenItIsFoundAtThatScale()
    {
        Assert.Equal(0, Replay("3 MouseMoveTo \"Back\" > \"Start\"\n"));
        var position = Assert.Single(WidgetGame.MousePositions);
        WidgetGame.Scale = 2;

        Assert.Equal(0, Replay("3 MouseMoveTo \"Back\" > \"Start\"\n3 MouseButtonDown Left\n4 MouseButtonUp Left\n"));

        Assert.Equal(["Start"], WidgetGame.Clicks);
        Assert.InRange(Vector2.Distance(position * 2, WidgetGame.MousePositions[0]), 0, 2);
    }

    [Fact]
    public void WhenAReplayThatMovesToAWidgetIsRecorded_ThenTheRecordingHasWhereTheWidgetWas()
    {
        Assert.Equal(0, Replay("2 MouseMove 5 6 0 0\n3 MouseMoveTo \"Back\" > \"Start\"\n"));

        var position = WidgetGame.MousePositions[1];
        var movement = position - new Vector2(5, 6);
        var line = Assert.Single(System.IO.File.ReadAllLines(_recordingPath), line => line.StartsWith("3 Mouse", StringComparison.Ordinal));
        Assert.Equal(FormattableString.Invariant($"3 MouseMove {position.X} {position.Y} {movement.X} {movement.Y}"), line);
    }

    [Theory]
    [InlineData(1, "\"Back\" > \"Start\"")]
    [InlineData(3, "\"Back\" > \"Stop\"")]
    [InlineData(3, "\"Start\"")]
    [InlineData(3, "\"#menu bar\" > \"File\" > \"Open\"")]
    [InlineData(3, "\"Back\" > \"Covered\"")]
    [InlineData(3, "\"Back\" > \"Below\"")]
    public void GivenAWidgetThatCannotBeClicked_WhenAReplayMovesToIt_ThenTheReplayStopsWithAnError(int frame, string names)
    {
        var exitCode = Replay($"{frame} MouseMoveTo {names}\n{frame} MouseButtonDown Left\n9 Time 0.01\n");

        Assert.Equal(1, exitCode);
        Assert.Empty(WidgetGame.MousePositions);
        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains($"The replay stops at frame {frame}: ", message, StringComparison.Ordinal);
        Assert.Contains($"the widget {names} in", message, StringComparison.Ordinal);
    }

    private int Replay(string text)
    {
        System.IO.File.WriteAllText(_path, text);
        var gameOptions = new GameOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 256,
            Height = 256,
            Automation = new GameAutomationOptions
            {
                ReplayInput = Encoding.UTF8.GetBytes(_path),
                RecordInput = Encoding.UTF8.GetBytes(_recordingPath)
            }
        };
        return Game.Run<WidgetGame>(gameOptions);
    }
}
