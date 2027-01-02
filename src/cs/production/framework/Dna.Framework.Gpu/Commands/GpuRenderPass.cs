// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public readonly struct GpuRenderPass
{
    public GpuTexture ColorTarget { get; init; }

    public Color ClearColor { get; init; }

    public GpuTexture ResolveTarget { get; init; }

    public GpuTexture DepthTarget { get; init; }

    public float ClearDepth { get; init; }

    public bool IsDepthKept { get; init; }

    internal Vector4 GetClearValues()
    {
        var isLinear = !ColorTarget.IsNone && GpuPixelFormatFunctions.TakesLinearColors(ColorTarget.Format);
        return isLinear ? ClearColor.ToLinear() : ClearColor.ToVector4();
    }
}
