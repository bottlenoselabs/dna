// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct DrawFrame
{
    private readonly long _number;

    internal DrawFrame(long number)
    {
        _number = number;
    }

    public GpuCommands Commands => App.GetDrawnFrame(_number).Commands;

    public MemoryAllocatorLinearCpu MemoryCpu => new(App.GetStack(ref App.GetDrawnFrame(_number)));

    public MemoryAllocatorLinearGpu MemoryGpu => Commands.MemoryGpu;

    public bool TryGetRenderTarget(out GpuTexture renderTarget)
    {
        renderTarget = App.GetDrawnFrame(_number).RenderTarget;
        return renderTarget.IsAlive;
    }
}
