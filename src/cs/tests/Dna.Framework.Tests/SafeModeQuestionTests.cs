// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class SafeModeQuestionTests
{
    private const string Log = "The newest log in this folder says why:\n/players/logs";
    private const string Question = "Do you want to start arenaOS in safe mode? It uses the default settings, and yours are kept unless you change them there.";

    [Theory]
    [InlineData("/players/logs", false, Log + "\n\n" + Question)]
    [InlineData("", false, Question)]
    [InlineData("/players/logs", true, Log)]
    [InlineData("", true, "")]
    public void WhenTheMessageIsWritten_ThenItSaysWhereTheLogIsAndAsksOnlyOutsideOfSafeMode(
        string logFolder,
        bool isSafeMode,
        string expected)
    {
        var text = new byte[SafeModeQuestion.MaximumTextLength];

        var length = SafeModeQuestion.WriteText(text, "arenaOS"u8, Encoding.UTF8.GetBytes(logFolder), isSafeMode);

        Assert.Equal(expected, Encoding.UTF8.GetString(text, 0, length));
    }

    [Fact]
    public void GivenAVeryLongFolder_WhenTheMessageIsWritten_ThenItStillFits()
    {
        var text = new byte[SafeModeQuestion.MaximumTextLength];
        var folder = new byte[Files.MaximumPathLength];
        folder.AsSpan().Fill((byte)'a');

        var length = SafeModeQuestion.WriteText(text, "arenaOS"u8, folder, false);

        Assert.EndsWith("change them there.", Encoding.UTF8.GetString(text, 0, length), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("arenaOS", "arenaOS")]
    [InlineData("A game with a title that is far too long", "A game with a title that is far")]
    [InlineData("A game with a title that is faé", "A game with a title that is fa")]
    public void WhenATitleIsCut_ThenItFitsAndHasOnlyWholeCharacters(string title, string expected)
    {
        var cut = SafeModeQuestion.CutTitle(Encoding.UTF8.GetBytes(title));

        Assert.Equal(expected, Encoding.UTF8.GetString(cut.AsUtf8()));
    }

    [Fact]
    public void WhenAGamesArgumentsDoNotAutomateIt_ThenAPersonPlaysIt()
    {
        var options = new GameOptions { Id = "dna.tests"u8 };

        Assert.True(IsAsked(options));
        Assert.True(IsAsked(options, "--safe-mode"));
        Assert.True(IsAsked(options, "--hard-budgets"));
    }

    [Fact]
    public void WhenAGameIsAutomatedOrHasNoWindowOrHasRawAssets_ThenNobodyPlaysIt()
    {
        var options = new GameOptions { Id = "dna.tests"u8 };

        Assert.False(IsAsked(options, "--frame-count=60"));
        Assert.False(IsAsked(options, "--record-input=input.txt"));
        Assert.False(IsAsked(options, "--replay-input=input.txt"));
        Assert.False(SafeModeQuestion.IsPlayedByAPerson(options, default, false, false));
        Assert.False(SafeModeQuestion.IsPlayedByAPerson(options, default, true, true));
    }

    [Fact]
    public void WhenAGamesOptionsAutomateIt_ThenNobodyPlaysIt()
    {
        var frameCount = new GameAutomationOptions { FrameCount = 60 };
        var recordInput = new GameAutomationOptions { RecordInput = "input.txt"u8 };
        var replayInput = new GameAutomationOptions { ReplayInput = "input.txt"u8 };

        Assert.False(IsAsked(CreateOptions(frameCount)));
        Assert.False(IsAsked(CreateOptions(recordInput)));
        Assert.False(IsAsked(CreateOptions(replayInput)));
    }

    private static GameOptions CreateOptions(GameAutomationOptions automation)
    {
        return new GameOptions
        {
            Id = "dna.tests"u8,
            Automation = automation
        };
    }

    private static bool IsAsked(scoped in GameOptions options, string argument = "")
    {
        _ = GameCommandLine.Read(Encoding.UTF8.GetBytes(argument), out var commandLine);
        return SafeModeQuestion.IsPlayedByAPerson(options, commandLine, true, false);
    }
}
