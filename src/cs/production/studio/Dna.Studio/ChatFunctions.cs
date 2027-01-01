// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class ChatFunctions
{
    private const int ReadBytes = 4096;

    private static StringSpan InputArgument => "\n--input-format\nstream-json"u8;

    private static StringSpan ResumeArgument => "\n--fork-session\n--resume\n"u8;

    private static StringSpan SystemPrompt =>
        "You are Claude, in DNA Studio, an app next to a game that's made with DNA, a C# SDK for making games. You chat with the person who is making the game. You see the game only in the frames that come with a message, never its files, and you can't run anything, so ask for what you need to know. The window shows plain text, so keep answers short, use straight quotes, and don't use Markdown, bullets, tables or emoji."u8;

    public static bool HasRoom(in Chat chat)
    {
        return HasRoom(chat, GetQuestion(chat));
    }

    public static bool CanSend(in Chat chat)
    {
        return !chat.Program.IsAlive && !GetQuestion(chat).IsEmpty && HasRoom(chat);
    }

    public static bool CanRetry(in Chat chat)
    {
        if (chat.Program.IsAlive || chat.Messages.IsEmpty)
        {
            return false;
        }

        var isWhole = chat.Messages[^1].Ending == AnswerEnding.Whole;
        return isWhole ? HasRoom(chat, chat.GetText(chat.Messages[^2])) : !chat.Reader.IsFull;
    }

    public static void Send(ref Chat chat, StringSpan programName)
    {
        if (!CanSend(chat))
        {
            return;
        }

        Memory.Allocator.Free(chat.SentPng);
        chat.SentPng = chat.Frame.Png;
        chat.Frame.Png = default;
        chat.Frame.IsRemoveAsked = true;
        AskNext(
            ref chat,
            GetQuestion(chat),
            chat.Frame.Time,
            programName);
        chat.Draft.Clear();
    }

    public static void Retry(ref Chat chat, StringSpan programName)
    {
        if (!CanRetry(chat))
        {
            return;
        }

        ref var answer = ref chat.Messages[^1];
        if (answer.Ending == AnswerEnding.Whole)
        {
            AskNext(
                ref chat,
                chat.GetText(chat.Messages[^2]),
                chat.Messages[^2].FrameTime,
                programName);
            return;
        }

        chat.Text.Remove(answer.Start, answer.Length);
        chat.Messages.RemoveAt(chat.Messages.Count - 1);
        chat.ShownMessageCount = 0;
        CopySession(chat.EarlierSession, chat.Session);
        AddMessage(ref chat, ChatRole.Claude, default);
        Ask(ref chat, programName);
    }

    public static void ReadAnswer(ref Chat chat)
    {
        if (!chat.Program.IsAlive)
        {
            return;
        }

        WriteQuestion(ref chat);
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
        ForgetQuestion(ref chat);
        if (!chat.IsStopping)
        {
            AddMissingAnswerProblem(ref chat);
            EndAnswer(ref chat, chat.Problem.IsEmpty ? AnswerEnding.Whole : AnswerEnding.Failed);
        }

        chat.IsStopping = false;
    }

    public static void Stop(ref Chat chat)
    {
        if (chat.IsAnswering && !chat.Reader.IsDone)
        {
            StopProgram(ref chat, AnswerEnding.Stopped);
        }
        else
        {
            chat.Program.Stop();
        }
    }

    public static void Clear(ref Chat chat)
    {
        chat.Program.Stop();
        chat.IsStopping = chat.Program.IsAlive;
        chat.Messages.Clear();
        chat.Text.Clear();
        chat.Problem.Clear();
        chat.Session.Clear();
        Memory.Allocator.Free(chat.SentPng);
        chat.SentPng = default;
    }

    private static StringSpan GetQuestion(in Chat chat)
    {
        return chat.Draft.AsUtf8().Trim(" \n"u8);
    }

    private static bool HasRoom(in Chat chat, StringSpan question)
    {
        return chat.Messages.Count + 2 <= chat.Messages.Capacity && question.Length <= chat.Text.Capacity - chat.Text.Length;
    }

    private static void AskNext(
        ref Chat chat,
        StringSpan question,
        LocalTime frameTime,
        StringSpan programName)
    {
        CopySession(chat.Session, chat.EarlierSession);
        AddMessage(ref chat, ChatRole.User, question);
        chat.Messages[^1].Time = GetTime();
        chat.Messages[^1].FrameTime = frameTime;
        AddMessage(ref chat, ChatRole.Claude, default);
        Ask(ref chat, programName);
    }

    private static LocalTime GetTime()
    {
        return App.IsReplaying ? default : LocalTime.Now;
    }

    private static void Ask(ref Chat chat, StringSpan programName)
    {
        chat.Problem.Clear();
        chat.Reader.Clear();
        if (App.IsReplaying)
        {
            _ = chat.Problem.Append("Claude isn't asked in a replay, because each question costs money."u8);
            EndAnswer(ref chat, AnswerEnding.Failed);
            return;
        }

        var argumentsCapacity = programName.Length + InputArgument.Length + ClaudeCode.Arguments.Length + SystemPrompt.Length + ResumeArgument.Length + chat.Session.Length;
        var arguments = Memory.LocalStack.CreateStringBounded(argumentsCapacity);
        WriteArguments(chat, programName, arguments);
        var options = new ChildProgramOptions { IsOutputRead = true };
        var started = ChildProgram.Create(arguments, options);
        arguments.Destroy();
        if (started.IsError)
        {
            _ = chat.Problem.Append(started.Error);
            _ = chat.Problem.Append(ClaudeCode.NotStartedProblem);
            EndAnswer(ref chat, AnswerEnding.Failed);
            return;
        }

        chat.Program = started.Value;
        chat.Question = ClaudeMessage.Create(chat.GetText(chat.Messages[^2]), chat.SentPng.Bytes);
        chat.WrittenQuestionBytes = 0;
        WriteQuestion(ref chat);
    }

    private static void WriteQuestion(ref Chat chat)
    {
        if (!chat.Question.IsAlive || chat.IsStopping)
        {
            return;
        }

        var rest = chat.Question.AsUtf8()[chat.WrittenQuestionBytes..];
        while (!rest.IsEmpty)
        {
            var part = rest[..Math.Min(rest.Length, ChildProgram.MaximumWriteBytes)];
            if (chat.Program.WriteInput(part).IsError)
            {
                return;
            }

            chat.WrittenQuestionBytes += part.Length;
            rest = rest[part.Length..];
        }

        chat.Program.CloseInput();
        ForgetQuestion(ref chat);
    }

    private static void ForgetQuestion(ref Chat chat)
    {
        chat.Question.Destroy();
        chat.Question = default;
    }

    private static void WriteArguments(
        in Chat chat,
        StringSpan programName,
        StringBounded arguments)
    {
        _ = arguments.Append(programName);
        _ = arguments.Append(InputArgument);
        _ = arguments.Append(ClaudeCode.Arguments);
        _ = arguments.Append(SystemPrompt);
        if (!chat.Session.IsEmpty)
        {
            _ = arguments.Append(ResumeArgument);
            _ = arguments.Append(chat.Session);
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
            StopProgram(ref chat, AnswerEnding.Failed);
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

    private static void StopProgram(ref Chat chat, AnswerEnding ending)
    {
        chat.Program.Stop();
        chat.IsStopping = true;
        EndAnswer(ref chat, ending);
    }

    private static void EndAnswer(ref Chat chat, AnswerEnding ending)
    {
        ref var answer = ref chat.Messages[^1];
        answer.Ending = ending;
        answer.Time = GetTime();
        if (answer.Length > 0)
        {
            CopySession(chat.Reader.Session, chat.Session);
        }
    }

    private static void CopySession(StringBounded source, StringBounded destination)
    {
        destination.Clear();
        _ = destination.Append(source);
    }

    private static void AddMessage(
        ref Chat chat,
        ChatRole role,
        StringSpan text)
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
}
