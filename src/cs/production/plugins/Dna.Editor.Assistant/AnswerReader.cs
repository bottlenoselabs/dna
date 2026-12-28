// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Assistant;

internal struct AnswerReader
{
    public const int MaximumSessionBytes = 64;

    private const int MaximumLineBytes = 64 * 1024;

    public StringFixed Line;
    public StringFixed Session;
    public AnswerStatus Status;
    public bool HasText;
    public bool IsFull;
    public bool IsDone;

    public readonly bool IsAlive => Line.IsAlive && Session.IsAlive;

    public static AnswerReader Create()
    {
        return new AnswerReader
        {
            Line = StringFixed.Create(Memory.Allocator, MaximumLineBytes),
            Session = StringFixed.Create(Memory.Allocator, MaximumSessionBytes)
        };
    }

    public void Clear()
    {
        Line.Clear();
        Session.Clear();
        Status = AnswerStatus.Waiting;
        HasText = false;
        IsFull = false;
        IsDone = false;
    }

    public void Destroy()
    {
        Line.Destroy();
        Session.Destroy();
        this = default;
    }
}
