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

    [Fact]
    public void WhenAQuestionIsSent_ThenClaudeGetsItWithoutToolsAndItsAnswerIsInTheChat()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + FakeClaude.Say(" there") + FakeClaude.End());
        var chat = CreateWithDraft(" Say \"hi\" to C:\\dna 🌍 ");

        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.Equal("Say \"hi\" to C:\\dna 🌍", claude.Question);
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

        Assert.Equal(["--resume", "0128a83a"], claude.Arguments[^2..]);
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
        chat.Destroy();
    }

    [Fact]
    public void GivenNoAnswerYet_WhenItIsStopped_ThenTheQuestionIsTheDraftAgain()
    {
        using var claude = new FakeClaude(WaitForever);
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);

        ChatFunctions.Stop(ref chat);

        Assert.Equal("Hello", Encoding.UTF8.GetString(chat.Draft.AsUtf8()));
        Assert.True(chat.Messages.IsEmpty);
        Assert.Equal(0, chat.Text.Length);
        chat.Destroy();
    }

    [Fact]
    public void GivenNoAnswerYetAndANewDraft_WhenItIsStopped_ThenTheQuestionStaysInTheChat()
    {
        using var claude = new FakeClaude(WaitForever);
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        _ = chat.Draft.Append("Next"u8);

        ChatFunctions.Stop(ref chat);

        Assert.Equal("Next", Encoding.UTF8.GetString(chat.Draft.AsUtf8()));
        Assert.Equal(2, chat.Messages.Count);
        Assert.Equal("Hello", GetText(chat, 0));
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
        Assert.Equal("The last answer is still being stopped. Press Enter again.", Encoding.UTF8.GetString(chat.Problem.AsUtf8()));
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
    public void WhenThereIsNoAnswer_ThenThereIsAProblemAndTheQuestionIsTheDraftAgain(string script, string problem)
    {
        using var claude = new FakeClaude(script);
        var chat = CreateWithDraft("Hello");

        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.Equal(problem, Encoding.UTF8.GetString(chat.Problem.AsUtf8()));
        Assert.Equal("Hello", Encoding.UTF8.GetString(chat.Draft.AsUtf8()));
        Assert.True(chat.Messages.IsEmpty);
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
        Assert.Equal("Hello", Encoding.UTF8.GetString(chat.Draft.AsUtf8()));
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
        Assert.Equal("This chat is full. Start a new one.", Encoding.UTF8.GetString(chat.Problem.AsUtf8()));
        chat.Destroy();
    }

    [Fact]
    public void GivenNoClaudeCode_WhenAQuestionIsSent_ThenItIsOnlyInTheDraft()
    {
        var chat = CreateWithDraft("Hello");

        ChatFunctions.Send(ref chat, "dna-no-such-program"u8);

        Assert.False(chat.IsAnswering);
        Assert.True(chat.Messages.IsEmpty);
        Assert.Equal(0, chat.Text.Length);
        Assert.Equal("Hello", Encoding.UTF8.GetString(chat.Draft.AsUtf8()));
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

        Assert.Equal(question, claude.Question);
        chat.Destroy();
    }

    [Fact]
    public void GivenNoRoomForTheQuestion_WhenItIsSent_ThenItStaysInTheDraft()
    {
        var chat = CreateWithDraft("Hello");
        _ = chat.Text.Append(new byte[chat.Text.Capacity - 4]);

        ChatFunctions.Send(ref chat, "dna-no-such-program"u8);

        Assert.Equal("This chat is full. Start a new one.", Encoding.UTF8.GetString(chat.Problem.AsUtf8()));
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
    [InlineData("Hi", 2)]
    [InlineData("", 0)]
    public void GivenAStoppedAnswer_WhenMoreOfItComes_ThenItIsLeftOut(string part, int messageCount)
    {
        using var claude = new FakeClaude("trap 'cat late; exit 0' INT\n" + FakeClaude.Say("more").Trim() + " > late\n" + FakeClaude.Say(part) + ": > ready\n" + WaitForSignal);
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, claude.ProgramPath);
        claude.WaitForFile("ready");
        ChatFunctions.ReadAnswer(ref chat);

        ChatFunctions.Stop(ref chat);
        ReadWholeAnswer(ref chat);

        Assert.Equal(messageCount, chat.Messages.Count);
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
    public void GivenAProblem_WhenTheChatIsCleared_ThenThereIsNone()
    {
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, "dna-no-such-program"u8);

        ChatFunctions.Clear(ref chat);

        Assert.True(chat.Problem.IsEmpty);
        chat.Destroy();
    }

    [Fact]
    public void GivenAProblem_WhenTheQuestionIsSentAgain_ThenItIsAnswered()
    {
        using var claude = new FakeClaude(FakeClaude.Say("Hi") + FakeClaude.End());
        var chat = CreateWithDraft("Hello");
        ChatFunctions.Send(ref chat, "dna-no-such-program"u8);

        ChatFunctions.Send(ref chat, claude.ProgramPath);
        ReadWholeAnswer(ref chat);

        Assert.True(chat.Problem.IsEmpty);
        Assert.Equal("Hi", GetText(chat, 1));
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

    private static string GetText(in Chat chat, int index)
    {
        return Encoding.UTF8.GetString(chat.GetText(chat.Messages[index]));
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
