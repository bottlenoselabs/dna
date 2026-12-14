// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GameFrame
{
    private readonly long _number;

    internal GameFrame(long number)
    {
        _number = number;
    }

    public GpuCommands Commands => Game.GetFrame(_number).Commands;

    public TimeSpan ElapsedTime => Game.GetFrame(_number).ElapsedTime;

    public bool TryGetRenderTarget(out GpuTexture renderTarget)
    {
        ref var state = ref Game.GetFrame(_number);
        renderTarget = state.SwapchainFrame.IsAcquired ? state.SwapchainFrame.RenderTarget : default;
        return renderTarget.IsAlive;
    }

    public void End()
    {
        Game.EndFrame(_number);
    }
}
