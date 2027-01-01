// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;

namespace bottlenoselabs.Dna.Studio.Tests;

[Collection(nameof(AppSharedState))]
public sealed class ChatFunctionsTests
{
    private const string WaitForever = "exec sleep 600\n";
    private const string WaitForSignal = "i=0\nwhile [ $i -lt 1000000 ]; do i=$((i+1)); done\n";

    private static readonly TimeSpan MostTime = TimeSpan.FromSeconds(30);
    private static readonly DateTime FrameTime = new(2026, 12, 29, 12, 4, 11);

    [Fact]
    public void WhenAQuestionIsSent_ThenClaudeGetsItWithoutToolsAndItsAnswerIsInTheChat()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + FakeClaude.Say(" there") + FakeClaude.End());
        var chat = CreateWithDraft(" Say \"hi\" to C:\\dna 🌍 ");

        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.Equal("Say \"hi\" to C:\\dna 🌍", claude.ChatQuestion);
        Assert.Contains("--safe-mode", claude.Arguments);
        Assert.Contains("--tools=", claude.Arguments);
        Assert.DoesNotContain("--resume", claude.Arguments);
        Assert.Equal(2, chat.Messages.Count);
        Assert.Equal("Say \"hi\" to C:\\dna 🌍", GetText(chat, 0));
        Assert.Equal("Hi there", GetText(chat, 1));
        Assert.True(chat.Problem.IsEmpty);
        Assert.True(chat.Draft.IsEmpty);
        chat.Destroy();
    }

    [Fact]
    public void GivenAnAnsweredQuestion_WhenAnotherIsSent_ThenItGoesOnWithTheSameSession()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + FakeClaude.End());
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);
        _ = chat.Draft.Append("Next"u8);

        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.Equal(["--fork-session", "--resume", "0128a83a"], claude.Arguments[^3..]);
        Assert.Equal(4, chat.Messages.Count);
        chat.Destroy();
    }

    [Fact]
    public void GivenAnAnsweredQuestion_WhenTheChatIsCleared_ThenTheNextQuestionStartsANewSession()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + FakeClaude.End());
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);

        ChatFunctions.Clear(ref chat);
        _ = chat.Draft.Append("Next"u8);
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.DoesNotContain("--resume", claude.Arguments);
        Assert.Equal(2, chat.Messages.Count);
        Assert.Equal("Next", GetText(chat, 0));
        chat.Destroy();
    }

    [Fact]
    public void WhenPartOfAnAnswerComes_ThenItIsInTheChatBeforeTheRest()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + WaitForever);
        var chat = CreateWithDraft("Hello");

        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadUntilText(ref chat);

        Assert.Equal("Hi", GetText(chat, 1));
        Assert.True(chat.IsAnswering);
        chat.Destroy();
    }

    [Fact]
    public void GivenPartOfAnAnswer_WhenItIsStopped_ThenThePartAndItsSessionAreKeptAndTheProgramEnds()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + WaitForever);
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadUntilText(ref chat);

        ChatFunctions.Stop(ref chat);
        var isAnswering = chat.IsAnswering;
        ReadWholeAnswer(ref chat);

        Assert.False(isAnswering);
        Assert.Equal("Hi", GetText(chat, 1));
        Assert.Equal("0128a83a", Encoding.UTF8.GetString(chat.Session.AsUtf8()));
        Assert.True(chat.Draft.IsEmpty);
        Assert.True(chat.Problem.IsEmpty);
        Assert.Equal(AnswerEnding.Stopped, chat.Messages[1].Ending);
        chat.Destroy();
    }

    [Fact]
    public void GivenNoAnswerYet_WhenItIsStopped_ThenTheQuestionStaysInTheChatAndCanBeAskedAgain()
    {
        using var claude = new FakeClaude(WaitForever);
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);

        ChatFunctions.Stop(ref chat);
        var canRetryWhileStopping = ChatFunctions.CanRetry(chat);
        ReadWholeAnswer(ref chat);

        Assert.False(canRetryWhileStopping);
        Assert.True(ChatFunctions.CanRetry(chat));
        Assert.Equal(2, chat.Messages.Count);
        Assert.Equal("Hello", GetText(chat, 0));
        Assert.Equal(AnswerEnding.Stopped, chat.Messages[1].Ending);
        chat.Destroy();
    }

    [Fact]
    public void GivenAnAnswerThatIsBeingStopped_WhenAQuestionIsSent_ThenItStaysInTheDraft()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + WaitForever);
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadUntilText(ref chat);
        ChatFunctions.Stop(ref chat);
        _ = chat.Draft.Append("Next"u8);

        ChatFunctions.Send(ref chat, claude.ProgramPath);

        Assert.Equal("Next", Encoding.UTF8.GetString(chat.Draft.AsUtf8()));
        Assert.Equal(2, chat.Messages.Count);
        chat.Destroy();
    }

    [Fact]
    public void GivenAnAnswerIsComing_WhenTheChatIsCleared_ThenItIsEmptyAndTheProgramEnds()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + WaitForever);
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadUntilText(ref chat);

        ChatFunctions.Clear(ref chat);
        ReadWholeAnswer(ref chat);

        Assert.True(chat.Messages.IsEmpty);
        Assert.Equal(0, chat.Text.Length);
        Assert.True(chat.Session.IsEmpty);
        chat.Destroy();
    }

    [Fact]
    public void GivenAnAnswerIsComing_WhenAnotherQuestionIsSent_ThenItStaysInTheDraft()
    {
        using var claude = new FakeClaude(WaitForever);
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        _ = chat.Draft.Append("Next"u8);

        ChatFunctions.Send(ref chat, claude.ProgramPath);

        Assert.Equal("Next", Encoding.UTF8.GetString(chat.Draft.AsUtf8()));
        Assert.Equal(2, chat.Messages.Count);
        chat.Destroy();
    }

    [Theory]
    [InlineData("exit 3", "Claude Code ended before its answer did. Its messages are in DNA Studio's terminal.")]
    [InlineData("echo '{\"is_error\":false,\"type\":\"result\"}'", "Claude gave no answer.")]
    [InlineData("echo '{\"is_error\":true,\"result\":\"Credit balance is too low\",\"type\":\"result\"}'", "Credit balance is too low")]
    public void WhenThereIsNoAnswer_ThenThereIsAProblemAndTheQuestionStaysInTheChat(string script, string problem)
    {
        using var claude = new FakeClaude(script);
        var chat = CreateWithDraft("Hello");

        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.Equal(problem, Encoding.UTF8.GetString(chat.Problem.AsUtf8()));
        Assert.True(chat.Draft.IsEmpty);
        Assert.Equal("Hello", GetText(chat, 0));
        Assert.Equal(AnswerEnding.Failed, chat.Messages[1].Ending);
        chat.Destroy();
    }

    [Fact]
    public void WhenTheSignInIsNotAccepted_ThenClaudeCodeIsStoppedInsteadOfTryingAgain()
    {
        using var claude = new FakeClaude("echo '{\"type\":\"system\",\"subtype\":\"api_retry\",\"error\":\"authentication_failed\"}'\n" + WaitForever);
        var chat = CreateWithDraft("Hello");

        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.StartsWith("Anthropic didn't accept Claude Code's sign-in", Encoding.UTF8.GetString(chat.Problem.AsUtf8()), StringComparison.Ordinal);
        Assert.Equal(AnswerEnding.Failed, chat.Messages[1].Ending);
        chat.Destroy();
    }

    [Fact]
    public void GivenRoomForPartOfAnAnswer_WhenItComes_ThenTheRestIsCutOffAndClaudeCodeIsStopped()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + FakeClaude.Say("aaaa") + WaitForever);
        var chat = CreateWithDraft("Hello");
        _ = chat.Text.Append(new byte[chat.Text.Capacity - 8]);

        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.Equal("Hia", GetText(chat, 1));
        Assert.Equal("This chat is full, so the answer was cut off. Start a new one.", Encoding.UTF8.GetString(chat.Problem.AsUtf8()));
        Assert.Equal(AnswerEnding.Failed, chat.Messages[1].Ending);
        Assert.False(ChatFunctions.CanRetry(chat));
        chat.Destroy();
    }

    [Fact]
    public void GivenAFullChat_WhenAQuestionIsSent_ThenItStaysInTheDraft()
    {
        var chat = CreateWithDraft("Next");
        while (chat.Messages.Count < chat.Messages.Capacity)
        {
            _ = chat.Messages.Add(default);
        }

        ChatFunctions.Send(ref chat, "dna-no-such-program"u8);

        Assert.Equal("Next", Encoding.UTF8.GetString(chat.Draft.AsUtf8()));
        Assert.False(ChatFunctions.HasRoom(chat));
        chat.Destroy();
    }

    [Fact]
    public void GivenNoClaudeCode_WhenAQuestionIsSent_ThenItIsNotAnsweredAndSaysHowToInstallIt()
    {
        var chat = CreateWithDraft("Hello");

        ChatFunctions.Send(ref chat, "dna-no-such-program"u8);

        Assert.False(chat.IsAnswering);
        Assert.Equal("Hello", GetText(chat, 0));
        Assert.Equal(AnswerEnding.Failed, chat.Messages[1].Ending);
        Assert.Contains("Install Claude Code for the terminal", Encoding.UTF8.GetString(chat.Problem.AsUtf8()), StringComparison.Ordinal);
        chat.Destroy();
    }

    [Fact]
    public void GivenTheLongestDraft_WhenItIsSent_ThenClaudeGetsAllOfIt()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + FakeClaude.End());
        var chat = Chat.Create();
        var question = new string('a', chat.Draft.Capacity);
        _ = chat.Draft.Append(Encoding.UTF8.GetBytes(question));

        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.Equal(question, claude.ChatQuestion);
        chat.Destroy();
    }

    [Fact]
    public void GivenNoRoomForTheQuestion_WhenItIsSent_ThenItStaysInTheDraft()
    {
        var chat = CreateWithDraft("Hello");
        _ = chat.Text.Append(new byte[chat.Text.Capacity - 4]);

        ChatFunctions.Send(ref chat, "dna-no-such-program"u8);

        Assert.False(ChatFunctions.HasRoom(chat));
        Assert.True(chat.Messages.IsEmpty);
        Assert.Equal("Hello", Encoding.UTF8.GetString(chat.Draft.AsUtf8()));
        chat.Destroy();
    }

    [Fact]
    public void GivenAnAnsweredQuestion_WhenTheNextGetsNoAnswer_ThenItsOwnProblemIsShownAndTheSessionIsKept()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + FakeClaude.End());
        using var failing = new FakeClaude("echo '{\"type\":\"system\",\"session_id\":\"9999\"}'\nexit 3");
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);
        _ = chat.Draft.Append("Next"u8);

        ChatFunctions.Send(ref chat, failing.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.StartsWith("Claude Code ended before", Encoding.UTF8.GetString(chat.Problem.AsUtf8()), StringComparison.Ordinal);
        Assert.Equal("0128a83a", Encoding.UTF8.GetString(chat.Session.AsUtf8()));
        chat.Destroy();
    }

    [Fact]
    public void GivenTwoAnsweredQuestions_WhenTheSessionIsKept_ThenItIsOnlyThereOnce()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + FakeClaude.End());
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);
        _ = chat.Draft.Append("Next"u8);

        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.Equal("0128a83a", Encoding.UTF8.GetString(chat.Session.AsUtf8()));
        chat.Destroy();
    }

    [Theory]
    [InlineData("Hi")]
    [InlineData("")]
    public void GivenAStoppedAnswer_WhenMoreOfItComes_ThenItIsLeftOut(string part)
    {
        using var claude = new FakeClaude("trap 'cat late; exit 0' INT\n" + FakeClaude.Say("more").Trim() + " > late\n" + FakeClaude.Say(part) + ": > ready\n" + WaitForSignal);
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        claude.WaitForFile("ready");
        ChatFunctions.ReadAnswer(ref chat);

        ChatFunctions.Stop(ref chat);
        ReadWholeAnswer(ref chat);

        Assert.Equal(part, GetText(chat, 1));
        Assert.DoesNotContain("more", Encoding.UTF8.GetString(chat.Text.AsUtf8()), StringComparison.Ordinal);
        chat.Destroy();
    }

    [Fact]
    public void GivenAStoppedAnswerThatEnded_WhenAQuestionIsSent_ThenItIsAnswering()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + WaitForever);
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadUntilText(ref chat);
        ChatFunctions.Stop(ref chat);
        ReadWholeAnswer(ref chat);
        _ = chat.Draft.Append("Next"u8);

        ChatFunctions.Send(ref chat, claude.ProgramPath);

        Assert.True(chat.IsAnswering);
        Assert.Equal(4, chat.Messages.Count);
        chat.Destroy();
    }

    [Fact]
    public void GivenAProgramThatStillWrites_WhenItsFolderIsDeleted_ThenTheFolderIsGone()
    {
        var claude = new FakeClaude("trap '' INT\n: > ready\ni=0\nwhile [ $i -lt 2000 ]; do i=$((i+1)); : > \"late $i\"; done\n");
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        claude.WaitForFile("ready");
        chat.Destroy();

        claude.Dispose();

        Assert.False(claude.HasFolder);
    }

    [Fact]
    public void GivenAProblem_WhenTheChatIsCleared_ThenThereIsNone()
    {
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, "dna-no-such-program"u8);

        ChatFunctions.Clear(ref chat);

        Assert.True(chat.Problem.IsEmpty);
        chat.Destroy();
    }

    [Fact]
    public void GivenAProblem_WhenTheQuestionIsAskedAgain_ThenItIsAnsweredInItsPlace()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + FakeClaude.End());
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, "dna-no-such-program"u8);

        ChatFunctions.Retry(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.Equal("Hello", claude.ChatQuestion);
        Assert.True(chat.Problem.IsEmpty);
        Assert.Equal(2, chat.Messages.Count);
        Assert.Equal("Hi", GetText(chat, 1));
        Assert.Equal(AnswerEnding.Whole, chat.Messages[1].Ending);
        chat.Destroy();
    }

    [Fact]
    public void GivenPartOfAnAnswer_WhenTheQuestionIsAskedAgain_ThenTheNewAnswerReplacesIt()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + WaitForever);
        using var other = new FakeClaude(FakeClaude.Say("Yo") + FakeClaude.End());
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadUntilText(ref chat);
        ChatFunctions.Stop(ref chat);
        ReadWholeAnswer(ref chat);
        chat.Messages[1].Size.TextLength = 2;

        ChatFunctions.Retry(ref chat, other.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.Equal("Yo", GetText(chat, 1));
        Assert.Equal("HelloYo", Encoding.UTF8.GetString(chat.Text.AsUtf8()));
        Assert.Equal(0, chat.Messages[1].Size.TextLength);
        chat.Destroy();
    }

    [Fact]
    public void GivenPartOfASecondAnswer_WhenItsQuestionIsAskedAgain_ThenItGoesOnFromTheFirstAnswer()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + FakeClaude.End());
        using var second = new FakeClaude("echo '{\"type\":\"system\",\"session_id\":\"9999\"}'\n" + FakeClaude.Say("Part") + WaitForever);
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);
        _ = chat.Draft.Append("Next"u8);
        ChatFunctions.Send(ref chat, second.ProgramPath);
        ReadUntilText(ref chat);
        ChatFunctions.Stop(ref chat);
        ReadWholeAnswer(ref chat);
        var stoppedSession = Encoding.UTF8.GetString(chat.Session.AsUtf8());

        ChatFunctions.Retry(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.Equal("9999", stoppedSession);
        Assert.Equal("Next", claude.ChatQuestion);
        Assert.Equal("0128a83a", claude.Arguments[^1]);
        chat.Destroy();
    }

    [Fact]
    public void GivenAWholeAnswerFromAProgramThatIsStillRunning_WhenItIsStopped_ThenTheAnswerIsWhole()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + FakeClaude.End() + WaitForever);
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadUntilDone(ref chat);

        ChatFunctions.Stop(ref chat);
        ReadWholeAnswer(ref chat);

        Assert.Equal("Hi", GetText(chat, 1));
        Assert.Equal(AnswerEnding.Whole, chat.Messages[1].Ending);
        chat.Destroy();
    }

    [Fact]
    public void GivenAWholeAnswerFromAProgramThatIsStillRunning_WhenTheChatIsCleared_ThenItIsEmptyAndTheProgramEnds()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + FakeClaude.End() + WaitForever);
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadUntilDone(ref chat);

        ChatFunctions.Clear(ref chat);
        ReadWholeAnswer(ref chat);

        Assert.True(chat.Messages.IsEmpty);
        Assert.False(chat.IsStopping);
        chat.Destroy();
    }

    [Fact]
    public void GivenAProgramThatGoesOnAfterItIsStopped_WhenItIsStoppedAgain_ThenItEnds()
    {
        using var claude = new FakeClaude("trap 'trap - INT; : > stopped' INT\n" + FakeClaude.Say("Hi") + WaitForSignal + WaitForSignal);
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadUntilText(ref chat);
        ChatFunctions.Stop(ref chat);
        claude.WaitForFile("stopped");
        ChatFunctions.ReadAnswer(ref chat);
        var isStillRunning = chat.Program.IsAlive;

        ChatFunctions.Stop(ref chat);
        ReadWholeAnswer(ref chat);

        Assert.True(isStillRunning);
        Assert.Equal(AnswerEnding.Stopped, chat.Messages[1].Ending);
        chat.Destroy();
    }

    [Fact]
    public void GivenAnAnsweredQuestion_WhenItIsAskedAgain_ThenItsAnswerStaysAndTheNewOneIsAtTheEnd()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + FakeClaude.End());
        using var other = new FakeClaude(FakeClaude.Say("Yo") + FakeClaude.End());
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);
        _ = chat.Draft.Append("Next"u8);

        ChatFunctions.Retry(ref chat, other.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.Equal("Hello", other.ChatQuestion);
        Assert.Equal("0128a83a", other.Arguments[^1]);
        Assert.Equal(4, chat.Messages.Count);
        Assert.Equal("Hi", GetText(chat, 1));
        Assert.Equal("Hello", GetText(chat, 2));
        Assert.Equal("Yo", GetText(chat, 3));
        Assert.Equal("Next", Encoding.UTF8.GetString(chat.Draft.AsUtf8()));
        chat.Destroy();
    }

    [Fact]
    public void GivenAFrame_WhenAMessageIsSent_ThenClaudeGetsBothAndOnlyTheNextMessageHasNone()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + FakeClaude.End());
        var chat = CreateWithDraft("What is this?");
        var png = CreateFrame(ref chat, 1_000_000);

        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);
        var picture = claude.ChatPicture;
        var question = claude.ChatQuestion;
        var isRemoved = chat.Frame.IsRemoveAsked;
        chat.Frame = default;
        _ = chat.Draft.Append("And now?"u8);
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.Equal("What is this?", question);
        Assert.Equal(png, picture);
        Assert.True(isRemoved);
        Assert.Equal(FrameTime, chat.Messages[0].FrameTime);
        Assert.Empty(claude.ChatPicture);
        Assert.Equal(default, chat.Messages[2].FrameTime);
        chat.Destroy();
    }

    [Theory]
    [InlineData("exit 3", 0)]
    [InlineData("echo '{\"is_error\":false,\"type\":\"result\"}'", 0)]
    [InlineData(null, 2)]
    public void GivenAMessageWithAFrame_WhenItIsAskedAgain_ThenItsFrameIsSentAgain(string? script, int index)
    {
        using var first = new FakeClaude(script ?? (FakeClaude.Say("Hi") + FakeClaude.End()));
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + FakeClaude.End());
        var chat = CreateWithDraft("What is this?");
        var png = CreateFrame(ref chat, 100);
        ChatFunctions.Send(ref chat, first.ProgramPath);
        ReadWholeAnswer(ref chat);

        ChatFunctions.Retry(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.Equal(png, claude.ChatPicture);
        Assert.Equal(FrameTime, chat.Messages[index].FrameTime);
        chat.Destroy();
    }

    [Fact]
    public void GivenAChatWithASentFrame_WhenItIsCleared_ThenTheNextMessageHasNoFrame()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + FakeClaude.End());
        var chat = CreateWithDraft("Hello");
        _ = CreateFrame(ref chat, 100);
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);
        chat.Frame = default;

        ChatFunctions.Clear(ref chat);
        _ = chat.Draft.Append("Next"u8);
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.Equal("Next", claude.ChatQuestion);
        Assert.Empty(claude.ChatPicture);
        chat.Destroy();
    }

    [Fact]
    public void GivenAProgramThatStillReads_WhenItWasStopped_ThenItGetsNoMoreOfTheQuestion()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        var folder = Directory.CreateTempSubdirectory("chat-");
        var chat = CreateWithDraft("Hello");
        _ = CreateFrame(ref chat, 1_000_000);
        var program = $"sh\n-c\ntrap '' INT; cd '{folder.FullName}'; echo > ready; while [ ! -e go ]; do :; done; cat > read";
        ChatFunctions.Send(ref chat, Encoding.UTF8.GetBytes(program));
        var writtenBytes = chat.WrittenQuestionBytes;
        WaitForFile(folder, "ready", 1);
        ChatFunctions.Stop(ref chat);
        System.IO.File.WriteAllText(Path.Combine(folder.FullName, "go"), string.Empty);
        WaitForFile(folder, "read", writtenBytes);

        ChatFunctions.ReadAnswer(ref chat);

        Assert.InRange(writtenBytes, 1, 1_000_000);
        Assert.Equal(writtenBytes, chat.WrittenQuestionBytes);
        chat.Destroy();
        folder.Delete(true);
    }

    [Fact]
    public void GivenAQuestionThatIsBeingWritten_WhenTheChatIsCleared_ThenTheRestIsForgotten()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        var chat = CreateWithDraft("Hello");
        _ = CreateFrame(ref chat, 1_000_000);
        ChatFunctions.Send(ref chat, "sh\n-c\nexec sleep 60"u8);
        var wasWriting = chat.Question.IsAlive;
        var writtenBytes = chat.WrittenQuestionBytes;

        ChatFunctions.Clear(ref chat);
        ReadWholeAnswer(ref chat);

        Assert.True(wasWriting);
        Assert.Equal(writtenBytes, chat.WrittenQuestionBytes);
        Assert.False(chat.Question.IsAlive);
        chat.Destroy();
    }

    [Fact]
    public void GivenAQuestionThatClaudeCodeDoesNotRead_WhenItIsStopped_ThenTheNextIsWhole()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + FakeClaude.End());
        var chat = CreateWithDraft("Hello");
        _ = CreateFrame(ref chat, 1_000_000);
        ChatFunctions.Send(ref chat, "sh\n-c\nexec sleep 60"u8);
        ChatFunctions.Stop(ref chat);
        ReadWholeAnswer(ref chat);
        chat.Frame = default;
        _ = chat.Draft.Append("Next"u8);

        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.Equal("Next", claude.ChatQuestion);
        Assert.Empty(claude.ChatPicture);
        chat.Destroy();
    }

    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    public void GivenAnAnsweredQuestion_WhenAskedIfItCanBeAskedAgain_ThenItNeedsRoomForIt(int freeBytes, bool canRetry)
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + FakeClaude.End());
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);
        _ = chat.Text.Append(new byte[chat.Text.Capacity - chat.Text.Length - freeBytes]);

        var isRetryable = ChatFunctions.CanRetry(chat);

        Assert.Equal(canRetry, isRetryable);
        chat.Destroy();
    }

    [Fact]
    public void WhenAQuestionIsAnswered_ThenTheAnswerHasATimeOnlyOnceItIsDone()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + FakeClaude.End());
        var chat = CreateWithDraft("Hello");
        var start = DateTime.Now;

        ChatFunctions.Send(ref chat, claude.ProgramPath);
        var timeWhileAnswering = chat.Messages[1].Time;
        ReadWholeAnswer(ref chat);

        Assert.Equal(default, timeWhileAnswering);
        Assert.InRange(chat.Messages[0].Time, start, DateTime.Now);
        Assert.InRange(chat.Messages[1].Time, chat.Messages[0].Time, DateTime.Now);
        chat.Destroy();
    }

    [Fact]
    public void GivenADraftBetweenEmptyLines_WhenItIsSent_ThenOnlyTheLinesWithinAreKept()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + FakeClaude.End());
        var chat = CreateWithDraft("\n one\n\ntwo \n");

        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.Equal("one\n\ntwo", GetText(chat, 0));
        Assert.Equal("one\n\ntwo", claude.ChatQuestion);
        chat.Destroy();
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("  ", false)]
    [InlineData(" \n", false)]
    [InlineData(" Hello ", true)]
    public void GivenADraft_WhenAskedIfItCanBeSent_ThenOnlyWordsCan(string draft, bool canSend)
    {
        var chat = CreateWithDraft(draft);

        var isSendable = ChatFunctions.CanSend(chat);

        Assert.Equal(canSend, isSendable);
        chat.Destroy();
    }

    [Fact]
    public void GivenAReplay_WhenAQuestionIsSent_ThenClaudeIsNotAsked()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + FakeClaude.End());
        var chat = CreateWithDraft("Hello");
        ref var state = ref GetAppState();
        state.IsReplaying = true;

        ChatFunctions.Send(ref chat, claude.ProgramPath);
        state.IsReplaying = false;

        Assert.False(chat.Program.IsAlive);
        Assert.All(chat.Messages.AsSpan().ToArray(), message => Assert.Equal(default, message.Time));
        Assert.StartsWith("Claude isn't asked in a replay", Encoding.UTF8.GetString(chat.Problem.AsUtf8()), StringComparison.Ordinal);
        chat.Destroy();
    }

    [Fact]
    public void WhenTheResultIsAnError_ThenClaudeCodeIsLeftToEndByItself()
    {
        using var claude = new FakeClaude("trap ': > stopped' INT\necho '{\"is_error\":true,\"result\":\"Overloaded\"}'\nsleep 0.2\n");
        var chat = CreateWithDraft("Hello");

        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.Equal("Overloaded", Encoding.UTF8.GetString(chat.Problem.AsUtf8()));
        Assert.False(claude.HasFile("stopped"));
        chat.Destroy();
    }

    [Fact]
    public void GivenAnAnswerIsComing_WhenTheChatIsDestroyed_ThenTheProgramIsStopped()
    {
        using var claude = new FakeClaude("trap ': > stopped; exit 0' INT\n" + FakeClaude.Say("Hi") + WaitForSignal);
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadUntilText(ref chat);

        chat.Destroy();

        claude.WaitForFile("stopped");
    }

    [Fact]
    public void GivenAProgramThatEndedBeforeItsOutput_WhenTheAnswerIsRead_ThenItIsWhole()
    {
        using var claude = new FakeClaude("{ sleep 0.2\n" + FakeClaude.Say("Hi") + FakeClaude.End() + "} &\n");
        var chat = CreateWithDraft("Hello");

        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.Equal("Hi", GetText(chat, 1));
        Assert.True(chat.Problem.IsEmpty);
        chat.Destroy();
    }

    [Fact]
    public void GivenAnotherProgramHoldsTheOutput_WhenTheAnswerIsDone_ThenItIsNotWaitedFor()
    {
        using var claude = new FakeClaude("sleep 60 &\necho $! > other\n" + FakeClaude.Say("Hi") + FakeClaude.End());
        var chat = CreateWithDraft("Hello");

        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.Equal("Hi", GetText(chat, 1));
        claude.EndProgramIn("other");
        chat.Destroy();
    }

    private static unsafe ref AppSharedState GetAppState()
    {
        _ = App.IsReplaying;
        return ref *Memory.GetSharedState<AppSharedState>("App"u8, out _);
    }

    private static Chat CreateWithDraft(string draft)
    {
        var chat = Chat.Create();
        _ = chat.Draft.Append(Encoding.UTF8.GetBytes(draft));
        return chat;
    }

    private static void WaitForFile(
        DirectoryInfo folder,
        string name,
        int length)
    {
        var file = new FileInfo(Path.Combine(folder.FullName, name));
        var start = Stopwatch.GetTimestamp();
        while (!file.Exists || file.Length < length)
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < MostTime);
            System.Threading.Thread.Sleep(1);
            file.Refresh();
        }
    }

    private static byte[] CreateFrame(ref Chat chat, int length)
    {
        var png = new byte[length];
        for (var i = 0; i < length; i++)
        {
            png[i] = (byte)(i * 7);
        }

        chat.Frame.Png = Memory.Allocator.Allocate(length);
        png.CopyTo(chat.Frame.Png.Bytes);
        chat.Frame.Time = FrameTime;
        return png;
    }

    private static string GetText(in Chat chat, int index)
    {
        return Encoding.UTF8.GetString(chat.GetText(chat.Messages[index]).AsUtf8());
    }

    private static void ReadWholeAnswer(ref Chat chat)
    {
        var start = Stopwatch.GetTimestamp();
        while (chat.Program.IsAlive)
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < MostTime);
            ChatFunctions.ReadAnswer(ref chat);
            System.Threading.Thread.Sleep(1);
        }
    }

    private static void ReadUntilDone(ref Chat chat)
    {
        var start = Stopwatch.GetTimestamp();
        while (!chat.Reader.IsDone)
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < MostTime);
            ChatFunctions.ReadAnswer(ref chat);
            System.Threading.Thread.Sleep(1);
        }
    }

    private static void ReadUntilText(ref Chat chat)
    {
        var start = Stopwatch.GetTimestamp();
        while (chat.Messages[^1].Length == 0)
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < MostTime);
            ChatFunctions.ReadAnswer(ref chat);
            System.Threading.Thread.Sleep(1);
        }
    }
}
