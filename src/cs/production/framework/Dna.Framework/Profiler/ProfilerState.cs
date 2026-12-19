// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct ProfilerState
{
    public bool IsWanted;
    public bool IsRecording;
    public bool IsFull;
    public ulong ThreadId;
    public long FrameStartTicks;
    public long FrameNumber;
    public int Window;
    public int NodeCount;
    public int OpenCount;
    public int SkippedCount;
    public int CurrentNode;
    public int AveragedFrameCount;
    public int BlockCount;
    public int FrameCount;
    public ProfilerOpenBlocks Open;
    public ProfilerNodes Nodes;
    public ProfilerBlocks Blocks;
    public ProfilerFrameSeconds FrameSeconds;
}
