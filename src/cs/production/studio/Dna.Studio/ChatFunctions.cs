// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class ChatFunctions
{
    private const int ReadBytes = 4096;

    public static ReadOnlySpan<byte> ProgramName => "claude"u8;

    private static ReadOnlySpan<byte> Arguments =>
        "\n-p\n--safe-mode\n--tools=\n--strict-mcp-config\n--disable-slash-commands\n--output-format\nstream-json\n--verbose\n--include-partial-messages\n--system-prompt\n"u8;

    private static ReadOnlySpan<byte> ResumeArgument => "\n--resume\n"u8;

    private static ReadOnlySpan<byte> SystemPrompt =>
        "You are Claude, in DNA Studio, an app next to a game that's made with DNA, a C# SDK for making games. You chat with the person who is making the game. You can't see the game or its files, and you can't run anything, so ask for what you need to know. The window is narrow and shows plain text, so keep answers short, use straight quotes, and don't use Markdown, bullets, tables or emoji."u8;

    public static void Send(ref Chat chat, ReadOnlySpan<byte> programName)
    {
        var question = chat.Draft.AsUtf8().Trim((byte)' ');
        if (question.IsEmpty || chat.IsAnswering)
        {
            return;
        }

        chat.Problem.Clear();
        if (Game.IsReplaying)
        {
            _ = chat.Problem.Append("Claude isn't asked in a replay, because each question costs money."u8);
            return;
        }

        if (chat.IsStopping)
        {
            _ = chat.Problem.Append("The last answer is still being stopped. Press Enter again."u8);
            return;
        }

        if (chat.Messages.Count + 2 > chat.Messages.Capacity || question.Length > chat.Text.Capacity - chat.Text.Length)
        {
            _ = chat.Problem.Append("This chat is full. Start a new one."u8);
            return;
        }

        var argumentsCapacity = programName.Length + Arguments.Length + SystemPrompt.Length + ResumeArgument.Length + chat.Session.Length;
        var arguments = Memory.LocalStack.CreateStringBounded(argumentsCapacity);
        WriteArguments(chat, programName, arguments);
        var options = new ChildProgramOptions
        {
            Input = question,
            IsOutputRead = true
        };
        var started = ChildProgram.Create(arguments.AsUtf8(), options);
        arguments.Destroy();
        if (started.IsError)
        {
            _ = chat.Problem.Append(started.Error);
            _ = chat.Problem.Append(" The chat needs the claude command, which Claude Code's VS Code extension and desktop app don't add. Install Claude Code for the terminal, then start DNA Studio from a new one."u8);
            return;
        }

        chat.Program = started.Value;
        chat.Reader.Clear();
        AddMessage(ref chat, ChatRole.User, question);
        AddMessage(ref chat, ChatRole.Claude, default);
        chat.Draft.Clear();
    }

    public static void ReadAnswer(ref Chat chat)
    {
        if (!chat.Program.IsAlive)
        {
            return;
        }

        var hasProgramEnded = chat.Program.HasEnded(out _);
        Span<byte> received = stackalloc byte[ReadBytes];
        var length = chat.Program.ReadOutput(received, out var hasOutputEnded);
        while (length > 0)
        {
            if (!chat.IsStopping)
            {
                ReadPart(ref chat, received[..length]);
            }

            length = chat.Program.ReadOutput(received, out hasOutputEnded);
        }

        var isWhole = hasOutputEnded || chat.IsStopping || chat.Reader.IsDone;
        if (!hasProgramEnded || !isWhole)
        {
            return;
        }

        chat.Program.Destroy();
        if (!chat.IsStopping)
        {
            AddMissingAnswerProblem(ref chat);
            KeepAnswer(ref chat);
        }

        chat.IsStopping = false;
    }

    public static void Stop(ref Chat chat)
    {
        if (!chat.IsAnswering)
        {
            return;
        }

        chat.Program.Stop();
        chat.IsStopping = true;
        KeepAnswer(ref chat);
    }

    public static void Clear(ref Chat chat)
    {
        Stop(ref chat);
        chat.Messages.Clear();
        chat.Text.Clear();
        chat.Problem.Clear();
        chat.Session.Clear();
    }

    private static void WriteArguments(
        in Chat chat,
        ReadOnlySpan<byte> programName,
        StringBounded arguments)
    {
        _ = arguments.Append(programName);
        _ = arguments.Append(Arguments);
        _ = arguments.Append(SystemPrompt);
        if (!chat.Session.IsEmpty)
        {
            _ = arguments.Append(ResumeArgument);
            _ = arguments.Append(chat.Session.AsUtf8());
        }
    }

    private static void ReadPart(ref Chat chat, ReadOnlySpan<byte> received)
    {
        AnswerFunctions.Read(
            ref chat.Reader,
            received,
            chat.Text,
            chat.Problem);
        ref var answer = ref chat.Messages[^1];
        answer.Length = chat.Text.Length - answer.Start;
        if (chat.Reader.IsFull)
        {
            chat.Problem.Clear();
            _ = chat.Problem.Append("This chat is full, so the answer was cut off. Start a new one."u8);
        }

        if (!chat.Problem.IsEmpty && !chat.Reader.IsDone)
        {
            Stop(ref chat);
        }
    }

    private static void AddMissingAnswerProblem(ref Chat chat)
    {
        if (!chat.Problem.IsEmpty)
        {
            return;
        }

        if (!chat.Reader.IsDone)
        {
            _ = chat.Problem.Append("Claude Code ended before its answer did. Its messages are in DNA Studio's terminal."u8);
        }
        else if (chat.Messages[^1].Length == 0)
        {
            _ = chat.Problem.Append("Claude gave no answer."u8);
        }
    }

    private static void KeepAnswer(ref Chat chat)
    {
        if (chat.Messages[^1].Length > 0)
        {
            chat.Session.Clear();
            _ = chat.Session.Append(chat.Reader.Session.AsUtf8());
        }
        else if (chat.Draft.IsEmpty)
        {
            TakeQuestionBack(ref chat);
        }
    }

    private static void AddMessage(
        ref Chat chat,
        ChatRole role,
        ReadOnlySpan<byte> text)
    {
        var message = new ChatMessage
        {
            Role = role,
            Start = chat.Text.Length,
            Length = text.Length
        };
        _ = chat.Text.Append(text);
        _ = chat.Messages.Add(message);
    }

    private static void TakeQuestionBack(ref Chat chat)
    {
        RemoveLastMessage(ref chat);
        _ = chat.Draft.Append(chat.GetText(chat.Messages[^1]));
        RemoveLastMessage(ref chat);
    }

    private static void RemoveLastMessage(ref Chat chat)
    {
        ref readonly var message = ref chat.Messages[^1];
        chat.Text.Remove(message.Start, message.Length);
        chat.Messages.RemoveAt(chat.Messages.Count - 1);
    }
}
