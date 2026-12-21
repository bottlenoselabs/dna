// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[StructLayout(LayoutKind.Sequential)]
public readonly struct GpuSpan<T>
    where T : unmanaged
{
    internal GpuSpan(ulong address, int count)
    {
        Address = address;
        Count = count;
    }

    public ulong Address { get; }

    public int Count { get; }
}
