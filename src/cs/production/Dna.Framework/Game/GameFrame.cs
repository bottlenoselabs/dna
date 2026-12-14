// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GameFrame
{
    private readonly GpuSwapchainFrame _swapchainFrame;

    internal GameFrame(GpuCommands commands, GpuSwapchainFrame swapchainFrame)
    {
        Commands = commands;
        _swapchainFrame = swapchainFrame;
    }

    public GpuCommands Commands { get; }

    public GpuTexture RenderTarget => _swapchainFrame.RenderTarget;

    internal GpuSwapchainFrame SwapchainFrame => _swapchainFrame;
}
