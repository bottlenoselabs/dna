// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[StructLayout(LayoutKind.Sequential)]
public readonly struct MemoryEvent(
    long timestamp,
    long frame,
    long size,
    uint allocatorId,
    int callSite,
    int threadIndex,
    MemoryEventKind kind)
{
    public long Timestamp { get; } = timestamp;

    public long Frame { get; } = frame;

    public long Size { get; } = size;

    public uint AllocatorId { get; } = allocatorId;

    public int CallSite { get; } = callSite;

    public int ThreadIndex { get; } = threadIndex;

    public MemoryEventKind Kind { get; } = kind;
}
