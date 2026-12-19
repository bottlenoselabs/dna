// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
[StructLayout(LayoutKind.Sequential)]
internal struct VkPresentInfo
{
    public VkStructureType Type;
    public void* Next;
    public uint WaitSemaphoreCount;
    public ulong* WaitSemaphores;
    public uint SwapchainCount;
    public ulong* Swapchains;
    public uint* ImageIndices;
    public int* Results;
}
