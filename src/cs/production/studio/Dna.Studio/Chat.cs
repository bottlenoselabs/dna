// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Studio;

internal struct Chat
{
    private const int MaximumMessageCount = 512;
    private const int MaximumTextBytes = 128 * 1024;
    private const int MaximumProblemBytes = 4 * 1024;

    public StringBounded Draft;
    public StringBounded Text;
    public StringBounded Problem;
    public StringBounded Session;
    public StringBounded EarlierSession;
    public ArrayBounded<ChatMessage> Messages;
    public CapturedFrame Frame;
    public MemoryBlock SentPng;
    public StringBounded Question;
    public int WrittenQuestionBytes;
    public ChildProgram Program;
    public AnswerReader Reader;
    public int ShownMessageCount;
    public LocalTime ShownFrameTime;
    public bool IsStopping;
    public bool IsNewChatAsked;

    public readonly bool IsAlive => Draft.IsAlive && Text.IsAlive && Problem.IsAlive && Session.IsAlive && EarlierSession.IsAlive && Messages.IsAlive && Reader.IsAlive;

    public readonly bool IsAnswering => Program.IsAlive && !IsStopping;

    public static Chat Create()
    {
        return new Chat
        {
            Draft = StringBounded.Create(Memory.Allocator, ChildProgram.MaximumInputBytes),
            Text = StringBounded.Create(Memory.Allocator, MaximumTextBytes),
            Problem = StringBounded.Create(Memory.Allocator, MaximumProblemBytes),
            Session = StringBounded.Create(Memory.Allocator, AnswerReader.MaximumSessionBytes),
            EarlierSession = StringBounded.Create(Memory.Allocator, AnswerReader.MaximumSessionBytes),
            Messages = ArrayBounded.Create<ChatMessage>(Memory.Allocator, MaximumMessageCount),
            Reader = AnswerReader.Create()
        };
    }

    [UnscopedRef]
    public readonly StringSpan GetText(in ChatMessage message)
    {
        return Text.AsUtf8().Slice(message.Start, message.Length);
    }

    public void Destroy()
    {
        Program.Stop();
        Program.Destroy();
        Question.Destroy();
        Memory.Allocator.Free(SentPng);
        CapturedFrameFunctions.Destroy(ref Frame);
        Reader.Destroy();
        Messages.Destroy();
        EarlierSession.Destroy();
        Session.Destroy();
        Problem.Destroy();
        Text.Destroy();
        Draft.Destroy();
        this = default;
    }
}
