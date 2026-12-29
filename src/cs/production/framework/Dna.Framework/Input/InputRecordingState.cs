// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct InputRecordingState
{
    public MemoryBlock Block;
    public MemoryBlock Buffer;
    public MemoryBlock Compressed;
    public MemoryBlock Table;
    public ArrayDynamic<byte> Text;
    public InputRecordingText TextWriter;
    public FileWriter Writer;
    public bool IsText;
    public bool IsFailed;
    public bool HasSize;
    public int Length;
    public int HistoryLength;
    public int Position;
    public int Width;
    public int Height;
    public long Frame;
    public TimeSpan UnwrittenTime;
    public Vector2 MousePosition;
}
