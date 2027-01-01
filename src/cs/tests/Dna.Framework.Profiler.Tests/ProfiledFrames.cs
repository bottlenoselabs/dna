// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class ProfiledFrames
{
    private static readonly MemoryStack[] Stacks = new MemoryStack[ProfilerFrames.Length + 1];
    private static readonly long[] FrameNumbers = new long[Stacks.Length];

    private static long _number;

    public static void MarkNext()
    {
        Mark(Profiler.IsRecording ? _number + 1 : 1);
    }

    public static void Mark(long number)
    {
        if (number < _number)
        {
            Array.Clear(FrameNumbers);
        }

        if (Profiler.IsRecording)
        {
            Profiler.MarkFrame(number, ref TakeStack(), Memory.Allocator);
        }
        else
        {
            Profiler.MarkFrame(number);
        }

        _number = number;
    }

    public static void Stop()
    {
        Profiler.Stop();
        Profiler.RecordForTimeHistory(false);
        Profiler.HoldFrames(false);
        Profiler.MarkFrame(1);
        foreach (ref var stack in Stacks.AsSpan())
        {
            if (stack.IsAlive)
            {
                stack.Destroy();
            }
        }
    }

    private static ref MemoryStack TakeStack()
    {
        var index = 0;
        while (FrameNumbers[index] != _number && Profiler.IsFrameKept(FrameNumbers[index]))
        {
            index++;
        }

        FrameNumbers[index] = _number;
        ref var stack = ref Stacks[index];
        if (stack.IsAlive)
        {
            stack.Clear();
        }

        return ref stack;
    }
}
