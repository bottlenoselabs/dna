// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public readonly ref struct GpuArray<T>
    where T : unmanaged
{
    private readonly Span<T> _items;

    internal GpuArray(Span<T> items, ulong gpuAddress)
    {
        _items = items;
        GpuAddress = gpuAddress;
    }

    public bool IsAlive => GpuAddress != 0;

    public int Count => _items.Length;

    public ulong GpuAddress { get; }

    public Span<T> AsSpan()
    {
        return _items;
    }

    public GpuSpan<T> GetGpuSpan()
    {
        return new GpuSpan<T>(GpuAddress, Count);
    }

    public GpuSpan<T> GetGpuSpan(int start, int count)
    {
        if (start < 0 || count < 0 || start > Count - count)
        {
            Checks.Fail("A GpuArray of {0} items was asked for the {1} items at {2}, which aren't all in it."u8, Count, count, start);
            return default;
        }

        return new GpuSpan<T>(GpuAddress + ((ulong)start * (ulong)sizeof(T)), count);
    }
}
