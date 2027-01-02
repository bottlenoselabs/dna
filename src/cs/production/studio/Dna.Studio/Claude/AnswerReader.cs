// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct AnswerReader
{
    public const int MaximumSessionBytes = 64;
    public const int MaximumModelBytes = 128;

    private const int MaximumLineBytes = 64 * 1024;

    public StringBounded Line;
    public StringBounded Session;
    public StringBounded Model;
    public AnswerStatus Status;
    public bool HasText;
    public bool IsFull;
    public bool IsDone;

    public readonly bool IsAlive => Line.IsAlive && Session.IsAlive && Model.IsAlive;

    public static AnswerReader Create()
    {
        return new AnswerReader
        {
            Line = StringBounded.Create(Memory.Allocator, MaximumLineBytes),
            Session = StringBounded.Create(Memory.Allocator, MaximumSessionBytes),
            Model = StringBounded.Create(Memory.Allocator, MaximumModelBytes)
        };
    }

    public void Clear()
    {
        Line.Clear();
        Session.Clear();
        Model.Clear();
        Status = AnswerStatus.Waiting;
        HasText = false;
        IsFull = false;
        IsDone = false;
    }

    public void Destroy()
    {
        Line.Destroy();
        Session.Destroy();
        Model.Destroy();
        this = default;
    }
}
