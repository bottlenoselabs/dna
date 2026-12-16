// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct GameFrameState
{
    public long Number;
    public TimeSpan ElapsedTime;
    public GpuCommands Commands;
    public GpuSwapchainFrame SwapchainFrame;
    public GpuTexture RenderTarget;
    public ulong StateHash;
    public bool IsStateHashed;
    public bool IsStateChecked;

    public void AddToStateHash(ReadOnlySpan<byte> bytes)
    {
        if (!IsStateChecked)
        {
            return;
        }

        StateHash = GameStateHash.Add(IsStateHashed ? StateHash : GameStateHash.Empty, bytes);
        IsStateHashed = true;
    }
}
