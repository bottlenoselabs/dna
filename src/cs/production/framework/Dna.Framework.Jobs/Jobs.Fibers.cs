// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;
using Process = bottlenoselabs.Dna.Native.Process;

namespace bottlenoselabs.Dna.Framework;

public static partial class Jobs
{
    public const int DefaultFiberCount = 256;
    public const int MaximumFiberCount = 4096;

    private const int FiberStackBytes = 1024 * 1024;
    private const int UnguardedStackBytes = 64 * 1024;
    private const int FibersBesidesWorkers = 2;

    internal static nint BatchData
    {
        get => IsInitialized ? GetCurrentFiber().BatchData : 0;
        set => GetCurrentFiber().BatchData = value;
    }

    private static bool CreateFibers(ref JobsState state)
    {
        state.FibersBlock = state.Allocator.Allocate<JobFiber>(state.MaximumFiberCount);
        state.ThreadsBlock = state.Allocator.Allocate<JobThread>(MemoryState.MaximumThreadCount);
        if (state.FibersBlock.IsEmpty || state.ThreadsBlock.IsEmpty)
        {
            return false;
        }

        state.FibersBlock.Bytes.Clear();
        state.ThreadsBlock.Bytes.Clear();
        if (!ThreadFibers.IsSupported)
        {
            return true;
        }

        unsafe
        {
            var stacksBytes = (nuint)state.MaximumFiberCount * FiberStackBytes;
            state.FiberStacks = MemoryPages.Reserve(stacksBytes);
            if (state.FiberStacks == null)
            {
                return false;
            }

            Process.SetFiberStacks((nint)state.FiberStacks, stacksBytes);
        }

        return true;
    }

    private static void DestroyFibers(ref JobsState state)
    {
        foreach (ref readonly var fiber in state.FibersBlock.AsSpan<JobFiber>())
        {
            Memory.DestroyStack(fiber.LocalStack);
        }

        if (state.FiberStacks != null)
        {
            Process.SetFiberStacks(0, 0);
            MemoryPages.Release(state.FiberStacks, (nuint)state.MaximumFiberCount * FiberStackBytes);
        }

        state.Allocator.Free(state.ThreadsBlock);
        state.Allocator.Free(state.FibersBlock);
    }

    private static int TakeFiber()
    {
        ref var state = ref State;
        state.Lock.Enter();
        var number = state.FirstFreeFiber;
        if (number != 0)
        {
            state.FirstFreeFiber = GetFiber(number).Next;
        }
        else if (state.FiberCount < state.MaximumFiberCount)
        {
            number = ++state.FiberCount;
        }

        state.Lock.Exit();
        if (number == 0)
        {
            Process.Crash("More fibers are needed than there are, because too many jobs wait at once: raise JobsOptions.MaximumFiberCount."u8);
            return 0;
        }

        ref var fiber = ref GetFiber(number);
        if (fiber.StackPointer == 0 && !CreateFiber(ref fiber, number))
        {
            state.Lock.Enter();
            AddFreeFiber(ref state, number);
            state.Lock.Exit();
            Checks.Fail("There's no memory left for the stack of a fiber."u8);
            return 0;
        }

        return number;
    }

    private static bool CreateFiber(
        ref JobFiber fiber,
        int number)
    {
        var guardBytes = CpuMemoryInfo.Current.PageSize;
        var stackBytes = FiberStackBytes - guardBytes;
        var keptBytes = Process.KeptStackBytes;
        unsafe
        {
            var stack = State.FiberStacks + ((nint)(number - 1) * FiberStackBytes) + guardBytes;
            if (!MemoryPages.Commit(stack, (nuint)stackBytes))
            {
                return false;
            }

            if (keptBytes != 0 && !MemoryPages.CommitGuard(stack + keptBytes, (nuint)(stackBytes - keptBytes - UnguardedStackBytes)))
            {
                return false;
            }

            fiber.StackPointer = ThreadFibers.Create(new Span<byte>(stack, stackBytes), &RunFiber);
        }

        return true;
    }

    [UnmanagedCallersOnly]
    private static void RunFiber(nint argument)
    {
        FinishSwitch();
        TouchStackGuard();
        while (true)
        {
            RunUntilOwnStackIsReady();
            SwitchTo(0);
        }
    }

    private static void TouchStackGuard()
    {
        if (Process.KeptStackBytes == 0)
        {
            return;
        }

        unsafe
        {
            var stackEnd = State.FiberStacks + ((nint)GetThread().Fiber * FiberStackBytes);
            _ = Volatile.Read(ref *(stackEnd - UnguardedStackBytes - 1));
        }
    }

    private static void SwitchTo(int number)
    {
        ref var thread = ref GetThread();
        ref var from = ref GetCurrentFiber();
        ref var to = ref number == 0 ? ref thread.OwnStack : ref GetFiber(number);
        from.LocalStack = MemoryThreadFunctions.ExchangeStack(to.LocalStack);
        thread.LeftFiber = thread.Fiber;
        thread.Fiber = number;
        ThreadFibers.Switch(ref from.StackPointer, to.StackPointer);
        FinishSwitch();
    }

    private static void FinishSwitch()
    {
        ref var thread = ref GetThread();
        var number = thread.LeftFiber;
        var waitsFor = thread.LeftFiberWaitsFor;
        thread.LeftFiber = 0;
        thread.LeftFiberWaitsFor = default;
        if (number == 0)
        {
            return;
        }

        ref var state = ref State;
        var isReady = false;
        state.Lock.Enter();
        if (waitsFor.Slot == 0)
        {
            AddFreeFiber(ref state, number);
        }
        else if (waitsFor.IsDone)
        {
            state.SuspendedFiberCount++;
            AddReadyFiber(ref state, number);
            isReady = true;
        }
        else
        {
            ref var slot = ref GetSlot(waitsFor.Slot - 1);
            state.SuspendedFiberCount++;
            GetFiber(number).Next = slot.FirstFiber;
            slot.FirstFiber = number;
            _ = Interlocked.Increment(ref state.WaitingJobCount);
        }

        state.Lock.Exit();
        if (isReady)
        {
            WakeThreads(1);
        }
    }

    private static void AddFreeFiber(
        ref JobsState state,
        int number)
    {
        GetFiber(number).Next = state.FirstFreeFiber;
        state.FirstFreeFiber = number;
    }

    private static int AddReadyFibers(
        ref JobsState state,
        ref JobSlot slot)
    {
        var count = 0;
        var number = slot.FirstFiber;
        while (number != 0)
        {
            var next = GetFiber(number).Next;
            AddReadyFiber(ref state, number);
            _ = Interlocked.Decrement(ref state.WaitingJobCount);
            number = next;
            count++;
        }

        slot.FirstFiber = 0;
        return count;
    }

    private static void AddReadyFiber(
        ref JobsState state,
        int number)
    {
        ref var fiber = ref GetFiber(number);
        ref var queue = ref state.Queues[(int)fiber.Stage];
        fiber.Next = 0;
        if (queue.FirstFiber == 0)
        {
            queue.FirstFiber = number;
        }
        else
        {
            GetFiber(queue.LastFiber).Next = number;
        }

        queue.LastFiber = number;
        Volatile.Write(ref queue.ReadyCount, queue.ReadyCount + 1);
    }

    private static bool TryResumeFiber(
        FrameStage stage,
        Job waitsFor)
    {
        ref var state = ref State;
        ref var queue = ref state.Queues[(int)stage];
        if (Volatile.Read(ref queue.ReadyCount) == 0)
        {
            return false;
        }

        state.Lock.Enter();
        var number = queue.FirstFiber;
        var isLastToStop = false;
        if (number != 0)
        {
            queue.FirstFiber = GetFiber(number).Next;
            Volatile.Write(ref queue.ReadyCount, queue.ReadyCount - 1);
            Volatile.Write(ref state.SuspendedFiberCount, state.SuspendedFiberCount - 1);
            isLastToStop = state.SuspendedFiberCount == 0 && Volatile.Read(ref state.IsStopping) != 0;
        }

        state.Lock.Exit();
        if (number == 0)
        {
            return false;
        }

        if (isLastToStop)
        {
            WakeThreads(state.Workers.Count);
        }

        LeaveFor(number, waitsFor);
        return true;
    }

    private static bool TryWaitOnFiber(Job job)
    {
        if (!ThreadFibers.IsSupported)
        {
            return false;
        }

        var number = TakeFiber();
        if (number == 0)
        {
            return false;
        }

        LeaveFor(number, job);
        return true;
    }

    private static void LeaveFor(
        int number,
        Job waitsFor)
    {
        ref var thread = ref GetThread();
        if (thread.Fiber == 0)
        {
            thread.OwnStackWaitsFor = waitsFor;
        }
        else
        {
            thread.LeftFiberWaitsFor = waitsFor;
        }

        var startTicks = Stopwatch.GetTimestamp();
        SwitchTo(number);
        ref var fiber = ref GetCurrentFiber();
        fiber.OtherTicks += Stopwatch.GetTimestamp() - startTicks;
        Profiler.SkipBlocks(fiber.IsInJob);
    }

    private static ref JobFiber GetCurrentFiber()
    {
        return ref GetFiber(ref GetThread());
    }

    private static ref JobFiber GetFiber(ref JobThread thread)
    {
        return ref thread.Fiber == 0 ? ref thread.OwnStack : ref GetFiber(thread.Fiber);
    }

    private static ref JobFiber GetFiber(int number)
    {
        unsafe
        {
            return ref ((JobFiber*)State.FibersBlock.Address)[number - 1];
        }
    }

    private static ref JobThread GetThread()
    {
        ref var thread = ref MemoryThreadFunctions.Find();
        var isKnown = !Unsafe.IsNullRef(ref thread);
        if (!isKnown)
        {
            Checks.Fail("Jobs were used on more threads than the memory knows."u8);
        }

        unsafe
        {
            return ref ((JobThread*)State.ThreadsBlock.Address)[isKnown ? thread.Index : 0];
        }
    }
}
