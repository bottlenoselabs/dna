// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct MultisampledTextures
{
    public GpuTexture Color { get; private set; }

    public GpuTexture Depth { get; private set; }

    public readonly void Destroy()
    {
        Color.Destroy();
        Depth.Destroy();
    }

    public void Match(GpuTexture renderTarget)
    {
        if (Color.IsAlive && Color.Width == renderTarget.Width && Color.Height == renderTarget.Height)
        {
            return;
        }

        Gpu.WaitIdle();
        Destroy();
        Color = Create(renderTarget, renderTarget.Format);
        Depth = Create(renderTarget, GpuPixelFormat.Depth32Float);
    }

    private static GpuTexture Create(GpuTexture renderTarget, GpuPixelFormat format)
    {
        return Gpu.CreateRenderTexture(renderTarget.Width, renderTarget.Height, format, isMultisampled: true).Value;
    }
}
