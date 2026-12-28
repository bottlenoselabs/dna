// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Assistant;

internal struct Chat
{
    private const int MaximumMessageCount = 512;
    private const int MaximumTextBytes = 128 * 1024;
    private const int MaximumProblemBytes = 4 * 1024;

    public StringFixed Draft;
    public StringFixed Text;
    public StringFixed Problem;
    public StringFixed Session;
    public ArrayBounded<ChatMessage> Messages;
    public ChildProgram Program;
    public AnswerReader Reader;
    public bool IsStopping;

    public readonly bool IsAlive => Draft.IsAlive && Text.IsAlive && Problem.IsAlive && Session.IsAlive && Messages.IsAlive && Reader.IsAlive;

    public readonly bool IsAnswering => Program.IsAlive && !IsStopping;

    public static Chat Create()
    {
        return new Chat
        {
            Draft = StringFixed.Create(Memory.Allocator, ChildProgram.MaximumInputBytes),
            Text = StringFixed.Create(Memory.Allocator, MaximumTextBytes),
            Problem = StringFixed.Create(Memory.Allocator, MaximumProblemBytes),
            Session = StringFixed.Create(Memory.Allocator, AnswerReader.MaximumSessionBytes),
            Messages = ArrayBounded.Create<ChatMessage>(Memory.Allocator, MaximumMessageCount),
            Reader = AnswerReader.Create()
        };
    }

    public readonly ReadOnlySpan<byte> GetText(in ChatMessage message)
    {
        return Text.AsUtf8().Slice(message.Start, message.Length);
    }

    public void Destroy()
    {
        Program.Stop();
        Program.Destroy();
        Reader.Destroy();
        Messages.Destroy();
        Session.Destroy();
        Problem.Destroy();
        Text.Destroy();
        Draft.Destroy();
        this = default;
    }
}
