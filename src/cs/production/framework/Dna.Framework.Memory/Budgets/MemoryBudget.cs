// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct MemoryBudget : IStringFormattable
{
    private readonly TableHandle<MemoryBudgetState> _handle;

    internal MemoryBudget(TableHandle<MemoryBudgetState> handle)
    {
        _handle = handle;
    }

    public bool IsAlive => MemoryRegistryFunctions.IsAlive(_handle);

    public StringInline Name => IsAlive ? State.Name : default;

    public long Limit => IsAlive ? Volatile.Read(ref State.Limit) : 0;

    public long Allocated => IsAlive ? Volatile.Read(ref State.Allocated) : 0;

    public long Peak => IsAlive ? Volatile.Read(ref State.Peak) : 0;

    public bool IsOver => Allocated > Limit;

    public long OverCount => IsAlive ? Volatile.Read(ref State.OverCount) : 0;

    public bool IsMeasured => IsAlive && State.IsMeasured != 0;

    internal long OverBytes => IsAlive ? Volatile.Read(ref State.OverBytes) : 0;

    internal TableHandle<MemoryBudgetState> Handle => _handle;

    private ref MemoryBudgetState State => ref MemoryRegistryFunctions.GetBudget(_handle);

    [UnscopedRef]
    public StringFormatValue ToStringFormatValue()
    {
        return StringFormatValue.From(in this);
    }

    public int Write(
        Span<byte> destination,
        StringSpan format,
        out bool isWhole)
    {
        var name = Name;
        return Utf8.Write(name.AsUtf8(), destination, out isWhole);
    }

    public static implicit operator StringFormatValue(in MemoryBudget value)
    {
        return StringFormatValue.From(in value);
    }

    internal static MemoryBudget Create(
        StringInline name,
        long limit,
        bool isMeasured)
    {
        var handle = MemoryRegistryFunctions.AddBudget();
        if (handle.IsNone)
        {
            return default;
        }

        ref var state = ref MemoryRegistryFunctions.GetBudget(handle);
        state.Name = name;
        state.Limit = limit;
        state.IsMeasured = isMeasured ? 1 : 0;
        return new MemoryBudget(handle);
    }

    internal void Destroy()
    {
        MemoryRegistryFunctions.RemoveBudget(_handle);
    }

    internal bool TakeNewlyOver()
    {
        if (!IsAlive)
        {
            return false;
        }

        ref var state = ref State;
        var count = Volatile.Read(ref state.OverCount);
        var isNew = count != state.LoggedOverCount;
        state.LoggedOverCount = count;
        return isNew;
    }

    internal void SetMeasured(long allocated)
    {
        Add(allocated - Volatile.Read(ref State.Allocated));
    }

    internal void Add(long change)
    {
        ref var state = ref State;
        var allocated = Interlocked.Add(ref state.Allocated, change);
        var peak = Volatile.Read(ref state.Peak);
        while (allocated > peak)
        {
            var seen = Interlocked.CompareExchange(ref state.Peak, allocated, peak);
            if (seen == peak)
            {
                break;
            }

            peak = seen;
        }

        var limit = Volatile.Read(ref state.Limit);
        var allocatedBefore = allocated - change;
        if (allocatedBefore <= limit && allocated > limit)
        {
            Volatile.Write(ref state.OverBytes, allocated);
            _ = Interlocked.Increment(ref state.OverCount);
            if (Memory.IsInitialized)
            {
                Memory.CheckOverBudget(this, allocated);
            }
        }
    }
}
