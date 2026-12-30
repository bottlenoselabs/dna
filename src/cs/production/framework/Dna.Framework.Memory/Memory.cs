// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static partial class Memory
{
    internal const int DefaultBudgetCount = 4;
    private const long Megabyte = MemoryOptions.Megabyte;

    public static bool IsInitialized => MemoryRegistryFunctions.IsStateAlive();

    public static CpuMemoryInfo Cpu => CpuMemoryInfo.Current;


    public static long Size => IsInitialized ? State.Size : 0;

    public static long GivenBudgetBytes => IsInitialized ? State.GivenBudgetBytes : 0;

    public static long MinimumSize => IsInitialized ? State.MinimumSize : 0;

    public static bool IsStruggling => IsInitialized && Volatile.Read(ref State.OverBudgetCount) > 0;

    public static long FrameNumber => IsInitialized ? Volatile.Read(ref State.Frame) : 0;

    public static MemoryBudget GeneralBudget => GetBudget(0);

    public static MemoryBudget EntitiesBudget => GetBudget(1);

    public static MemoryBudget JobsBudget => GetBudget(2);

    public static MemoryBudget GpuBudget => GetBudget(3);

    public static ReadOnlySpan<MemoryBudget> Budgets => IsInitialized ? ((ReadOnlySpan<MemoryBudget>)State.Budgets)[..State.BudgetCount] : default;

    public static MemoryAllocator Allocator => IsInitialized ? State.Allocator : default;

    public static MemoryHeap Heap => IsInitialized ? State.Heap : default;

    public static MemoryStack LocalStack => MemoryThreadFunctions.GetStack();

    public static bool IsRecordingEvents
    {
        get => IsInitialized && Volatile.Read(ref State.IsRecordingEvents) != 0;
        set
        {
            if (IsInitialized)
            {
                Volatile.Write(ref State.IsRecordingEvents, value ? 1 : 0);
            }
        }
    }

    internal static long AskedSize => IsInitialized ? State.AskedSize : 0;

    internal static nint SharedRegistryAddress => MemoryRegistryFunctions.SharedRegistryAddress;

    private static ref MemoryState State => ref MemoryRegistryFunctions.GetState();

    public static Result Initialize(in MemoryOptions options)
    {
        if (IsInitialized)
        {
            Checks.Fail("The memory is already initialized: shut it down before initializing it again."u8);
            return Result.Success;
        }

        if (!TargetPlatform.IsBrowser && nint.Size != sizeof(long))
        {
            return new Error(ErrorCode.NotSupported, "This is a 32-bit program, and DNA only runs as a 64-bit one."u8);
        }

        var totalRam = CpuMemoryInfo.Current.TotalRam;
        var isUnified = CpuMemoryInfo.Current.IsSharedWithGpu;
        var stated = options.GeneralBudget + options.EntitiesBudget + options.JobsBudget + (isUnified ? options.GpuBudget : 0);
        var budgetOptions = options.Budgets;
        for (var i = 0; i < budgetOptions.Length; i++)
        {
            stated += budgetOptions[i].Size;
        }

        if (stated <= 0 || options.MinimumSize < 0)
        {
            return Error.Create(ErrorCode.OutOfRange, "The memory budgets add up to {0} bytes and the minimum is {1}: both need to be more than nothing."u8, stated, options.MinimumSize);
        }

        if (options.MaximumAllocatorCount is < 1 or > MemoryRegistryFunctions.MaximumAllocatorCount)
        {
            return Error.Create(ErrorCode.OutOfRange, "The memory can have from 1 to {0} allocators, and the options ask for {1}."u8, MemoryRegistryFunctions.MaximumAllocatorCount, options.MaximumAllocatorCount);
        }

        if (options.MaximumCallSiteCount is < 0 or > MemoryRegistryFunctions.MaximumCallSiteCount)
        {
            return Error.Create(ErrorCode.OutOfRange, "The memory can know from 0 to {0} places that allocate, and the options ask for {1}."u8, MemoryRegistryFunctions.MaximumCallSiteCount, options.MaximumCallSiteCount);
        }

        if (options.EventsPerThread < 0)
        {
            return Error.Create(ErrorCode.OutOfRange, "The memory can keep no events or more for each thread, and the options ask for {0}."u8, options.EventsPerThread);
        }

        if (options.MaximumStackBytes < MemoryStackFunctions.SmallestMaximumBytes || options.MaximumStackBytes > MemoryStackFunctions.LargestMaximumBytes)
        {
            return Error.Create(ErrorCode.OutOfRange, "A memory stack can hold from {0} to {1} bytes, and the options ask for {2}."u8, MemoryStackFunctions.SmallestMaximumBytes, MemoryStackFunctions.LargestMaximumBytes, options.MaximumStackBytes);
        }

        if (options.MinimumSize > totalRam)
        {
            return Error.Create(ErrorCode.OutOfMemory, "The game needs at least {0} MB of memory, and this computer has {1} MB."u8, options.MinimumSize / Megabyte, totalRam / Megabyte);
        }

        var declared = options.Size ?? stated;
        var size = declared;
        if (size < options.MinimumSize)
        {
            size = options.MinimumSize;
        }
        else if (size > totalRam)
        {
            size = totalRam;
        }

        MemoryRegistryFunctions.CreateSharedRegistry();
        Initialize(options, size, declared);
        return Result.Success;
    }

    internal static void AttachSharedRegistry(nint address)
    {
        MemoryRegistryFunctions.AttachSharedRegistry(address);
    }

    internal static T* GetSharedState<T>(StringInline name, out bool isNew)
        where T : unmanaged
    {
        unsafe
        {
            return GetSharedState<T>(name, 0, out isNew);
        }
    }

    internal static T* GetSharedState<T>(
        StringInline name,
        ulong layoutHash,
        out bool isNew)
        where T : unmanaged
    {
        unsafe
        {
            return (T*)MemoryRegistryFunctions.GetSharedState(
                name,
                layoutHash,
                sizeof(T),
                out isNew);
        }
    }

    public static void Shutdown()
    {
        if (!IsInitialized)
        {
            return;
        }

        ref var memory = ref State;
        memory.ThreadsLock.Enter();
        MemoryRegistryFunctions.EndMemory();
        FreeThreads(ref memory);
        memory.ThreadsLock.Exit();
        DestroyAllocators(withSource: true);
        DestroyAllocators(withSource: false);

        for (var i = 0; i < memory.BudgetCount; i++)
        {
            memory.Budgets[i].Destroy();
        }

        MemoryRegistryFunctions.Destroy();
    }

    public static MemoryBudget FindBudget(StringInline name)
    {
        var budgets = Budgets;
        for (var i = 0; i < budgets.Length; i++)
        {
            if (budgets[i].Name == name)
            {
                return budgets[i];
            }
        }

        return default;
    }

    public static MemoryAllocator CreateAllocator(MemoryBudget budget, StringInline name)
    {
        return CheckBudget(budget) ? MemoryAllocator.Create(budget, name) : default;
    }

    public static MemoryPool CreatePool(
        MemoryAllocator allocator,
        StringInline name,
        int blockSize,
        int blockCount,
        int alignment = 0)
    {
        return CheckAllocator(allocator) ? MemoryPool.Create(allocator, name, blockSize, blockCount, alignment == 0 ? Cpu.CacheLineSize : alignment) : default;
    }

    public static MemoryHeap CreateHeap(MemoryAllocator allocator, StringInline name)
    {
        return CheckAllocator(allocator) ? MemoryHeap.Create(allocator, name) : default;
    }

    public static MemoryCallSite FindCallSite(int callSite)
    {
        return new MemoryCallSite(callSite);
    }

    public static bool TryFormat(Span<byte> utf8Destination, out int bytesWritten)
    {
        bytesWritten = Strings.Format(
            utf8Destination,
            "Memory budgets: {0} MB, with {2} MB given out to {1} budgets (at least {3} MB)"u8,
            4,
            Size / Megabyte,
            Budgets.Length,
            GivenBudgetBytes / Megabyte,
            MinimumSize / Megabyte,
            out var isWhole);
        return isWhole;
    }

    internal static void InitializeDefault()
    {
        var options = new MemoryOptions { Size = null };
        var result = Initialize(options);
        if (result.IsError)
        {
            Initialize(options, options.MinimumSize, options.MinimumSize);
        }
    }

    internal static ref MemoryThreadState GetThread()
    {
        var threadId = Thread.CurrentId;
        ref var memory = ref State;
        ref var thread = ref Unsafe.NullRef<MemoryThreadState>();
        memory.ThreadsLock.Enter();
        if (memory.IsAlive != 0 && memory.Threads != null)
        {
            var count = memory.ThreadCount;
            var ended = -1;
            for (var i = 0; i < count; i++)
            {
                if (memory.GetThread(i).ThreadId == threadId)
                {
                    memory.ThreadsLock.Exit();
                    return ref memory.GetThread(i);
                }

                if (memory.GetThread(i).ThreadId == 0)
                {
                    ended = i;
                }
            }

            if (ended >= 0)
            {
                memory.GetThread(ended).ThreadId = threadId;
                memory.ThreadsLock.Exit();
                return ref memory.GetThread(ended);
            }

            if (count < MemoryState.MaximumThreadCount)
            {
                thread = ref memory.GetThread(count);
                thread = default;
                thread.Index = count;
                thread.ThreadId = threadId;
                Volatile.Write(ref memory.ThreadCount, count + 1);
            }
        }

        memory.ThreadsLock.Exit();
        if (Unsafe.IsNullRef(ref thread))
        {
            return ref thread;
        }

        if (memory.EventCapacity > 0)
        {
            var events = Allocator.Allocate<MemoryEvent>(memory.EventCapacity);
            Volatile.Write(ref thread.Events, (nint)events.Address);
        }

        return ref thread;
    }

    internal static void EndThread()
    {
        ref var thread = ref MemoryThreadFunctions.Find();
        if (Unsafe.IsNullRef(ref thread))
        {
            return;
        }

        DestroyStack(thread.Stack);
        thread.Stack = default;
        ref var memory = ref State;
        memory.ThreadsLock.Enter();
        thread.ThreadId = 0;
        memory.ThreadsLock.Exit();
    }

    internal static void BeginFrame(long number)
    {
        if (IsInitialized)
        {
            Volatile.Write(ref State.Frame, number);
        }
    }

    internal static void CheckOverBudget(MemoryBudget budget, long committed)
    {
        var limit = budget.Limit;
        if (Checks.IsEnabled && !budget.IsMeasured)
        {
            Checks.Fail("The memory budget '{0}' went over its {1} MB: {2} MB are in use. The memory command lists what uses it."u8, budget.Name, limit / Megabyte, committed / Megabyte);
        }
    }

    private static void Initialize(
        in MemoryOptions options,
        long size,
        long declaredSize)
    {
        var callSiteCount = Checks.IsEnabled ? options.MaximumCallSiteCount : 0;
        MemoryRegistryFunctions.BeginMemory(options.MaximumAllocatorCount, callSiteCount);
        MemoryStackFunctions.SetMaximum(options.MaximumStackBytes);
        ref var memory = ref State;
        memory.Size = size;
        memory.AskedSize = declaredSize;
        memory.MinimumSize = options.MinimumSize;
        memory.EventCapacity = options.EventsPerThread;
        memory.IsRecordingEvents = options.IsRecordingEvents ?? Checks.IsEnabled ? 1 : 0;

        var scale = size < declaredSize ? (double)size / declaredSize : 1;
        var isUnified = CpuMemoryInfo.Current.IsSharedWithGpu;
        AddBudget(CreateBudget("General"u8, options.GeneralBudget, scale));
        AddBudget(CreateBudget("Entities"u8, options.EntitiesBudget, scale));
        AddBudget(CreateBudget("Jobs"u8, options.JobsBudget, scale));
        AddBudget(MemoryBudget.Create("GPU"u8, (long)(options.GpuBudget * (isUnified ? scale : 1)), isMeasured: true));
        var budgetOptions = options.Budgets;
        for (var i = 0; i < budgetOptions.Length; i++)
        {
            ref readonly var budget = ref budgetOptions[i];
            AddBudget(CreateBudget(budget.Name, budget.Size, scale));
        }

        memory.GivenBudgetBytes = AddUpBudgets(ref memory, isUnified);
        memory.Allocator = CreateAllocator(GeneralBudget, "General"u8);
        memory.Heap = CreateHeap(memory.Allocator, "General heap"u8);
        memory.ThreadsBlock = memory.Allocator.Allocate<MemoryThreadState>(MemoryState.MaximumThreadCount);
        memory.Threads = (MemoryThreadState*)memory.ThreadsBlock.Address;
    }

    private static void FreeThreads(ref MemoryState memory)
    {
        Volatile.Write(ref memory.IsRecordingEvents, 0);
        var size = (nuint)memory.EventCapacity * (nuint)sizeof(MemoryEvent);
        for (var i = 0; i < memory.ThreadCount; i++)
        {
            ref var thread = ref memory.GetThread(i);
            DestroyStack(thread.Stack);
            var events = (byte*)thread.Events;
            if (events != null)
            {
                Volatile.Write(ref thread.Events, 0);
                _ = MemoryAllocatorFunctions.FreeFrom(memory.Allocator.Id, events, size, 0);
            }
        }

        memory.Threads = null;
        memory.ThreadCount = 0;
        memory.Allocator.Free(memory.ThreadsBlock);
        memory.ThreadsBlock = default;
    }

    private static void DestroyAllocators(bool withSource)
    {
        for (var id = MemoryRegistryFunctions.GetHighestAllocatorId(); id > 0; id--)
        {
            if (!MemoryRegistryFunctions.TryGetAllocatorId(id, out var allocator))
            {
                continue;
            }

            var hasSource = !MemoryRegistryFunctions.GetAllocator(allocator).Source.IsNone;
            if (hasSource == withSource)
            {
                MemoryAllocatorFunctions.ReportLeaks(allocator);
                MemoryAllocatorFunctions.Destroy(allocator);
            }
        }
    }

    internal static void DestroyStack(MemoryStack stack)
    {
        if (!stack.IsAlive)
        {
            return;
        }

        var topArray = stack.TopArray;
        if (Checks.IsEnabled && topArray != null)
        {
            Checks.Fail("Something was left on a thread's Memory.LocalStack, from {0}: destroy what's made there before the game ends."u8, MemoryStackFunctions.GetCallSite(topArray));
        }

        stack.Destroy();
    }

    private static MemoryBudget CreateBudget(
        StringInline name,
        long size,
        double scale)
    {
        var limit = Math.Max((long)(size * scale), CpuMemoryInfo.Current.PageSize);
        return MemoryBudget.Create(name, limit, isMeasured: false);
    }

    private static long AddUpBudgets(ref MemoryState memory, bool isUnified)
    {
        var given = 0L;
        for (var i = 0; i < memory.BudgetCount; i++)
        {
            var budget = memory.Budgets[i];
            var isGpusOwnMemory = budget.IsMeasured && !isUnified;
            given += isGpusOwnMemory ? 0 : budget.Limit;
        }

        return given;
    }

    private static void AddBudget(MemoryBudget budget)
    {
        ref var memory = ref State;
        memory.Budgets[memory.BudgetCount++] = budget;
    }

    private static MemoryBudget GetBudget(int index)
    {
        return IsInitialized && index < State.BudgetCount ? State.Budgets[index] : default;
    }

    private static bool CheckBudget(MemoryBudget budget)
    {
        if (budget.IsAlive && !budget.IsMeasured)
        {
            return true;
        }

        Checks.Fail("An allocator was asked of a memory budget that the memory doesn't have, or that DNA only measures. Initialize the memory first."u8);
        return false;
    }

    private static bool CheckAllocator(MemoryAllocator allocator)
    {
        if (allocator.IsAlive)
        {
            return true;
        }

        Checks.Fail("A pool or heap was asked of a memory allocator that was destroyed, or never made. Make one with Memory.CreateAllocator."u8);
        return false;
    }
}
