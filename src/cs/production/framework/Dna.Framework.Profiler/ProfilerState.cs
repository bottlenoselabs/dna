// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct ProfilerState
{
    public bool IsWanted;
    public bool IsWantedByTimeline;
    public bool AreFramesHeld;
    public bool AreFramesWantedHeld;
    public bool IsNextFrameTheFirst;
    public bool IsRecording;
    public bool IsFull;
    public bool IsFullOfJobs;
    public ulong ThreadId;
    public long FrameStartTicks;
    public long FrameTimeBudgetTicks;
    public MemoryThreadAllocations FrameStartAllocations;
    public nint ThreadAllocations;
    public long FrameNumber;
    public long FirstTimedFrame;
    public long TimedFrameCount;
    public long FirstKeptFrame;
    public long NewestKeptFrame;
    public int Window;
    public int NodeCount;
    public int OpenCount;
    public int SkippedCount;
    public int CurrentNode;
    public int AveragedFrameCount;
    public int BlockCount;
    public int FrameCount;
    public int WorkerCount;
    public int ListedWorkerCount;
    public int JobNodeCount;
    public int JobCount;
    public MemoryLock JobsLock;
    public ProfilerOpenBlocks Open;
    public ProfilerNodes Nodes;
    public ProfilerBlocks Blocks;
    public ProfilerFrameSeconds FrameSeconds;
    public ProfilerJobNodes JobNodes;
    public ProfilerJobs Jobs;
    public ProfilerWorkerNodes WorkerNodes;
    public ProfilerWorkers Workers;
    public ProfilerThreads Threads;
    public ProfilerFrames Frames;
    public ProfilerEventCounts EventCountsBeforeTheFirst;
    public ProfilerEventCounts EventCountsWhenLetGo;
    public nint Events;

    public readonly ref MemoryThreadAllocations GetThreadAllocations()
    {
        unsafe
        {
            return ref Unsafe.AsRef<MemoryThreadAllocations>((void*)ThreadAllocations);
        }
    }
}
