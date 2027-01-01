// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct AppFrameState
{
    public long Number;
    public GpuCommandPool CommandPool;
    public int MemoryIndex;
    public GpuTexture RenderTexture;
    public TimeSpan ElapsedTime;
    public ArrayFrozen<InputEvent> InputEvents;
    public int InputEventCount;
    public ulong StateHash;
    public GpuCommands Commands;
    public GpuSwapchainFrame SwapchainFrame;
    public GpuTexture RenderTarget;
    public TimeSpan MinimumFrameTime;
    public float DrawBudgetShare;
    public long DrawStartTicks;
    public long DrawJobsEndTicks;
    public long DrawEndTicks;
    public bool IsSubmitted;
    public bool IsStateHashed;
    public bool IsStateChecked;

    public void AddToStateHash(ReadOnlySpan<byte> bytes)
    {
        if (!IsStateChecked)
        {
            return;
        }

        StateHash = BytesHash.Add(IsStateHashed ? StateHash : BytesHash.Empty, bytes);
        IsStateHashed = true;
    }
}
