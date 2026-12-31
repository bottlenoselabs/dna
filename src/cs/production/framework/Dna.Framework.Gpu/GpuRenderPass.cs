// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public readonly struct GpuRenderPass
{
    public GpuTexture ColorTarget { get; init; }

    public ColorSrgb ClearColor { get; init; }

    public GpuTexture DepthTarget { get; init; }

    public float ClearDepth { get; init; }

    public bool IsDepthKept { get; init; }

    internal Vector4 GetClearValues()
    {
        var convertsToSrgb = !ColorTarget.IsNone && ColorTarget.Format is GpuFormat.Bgra8Srgb or GpuFormat.Rgba8Srgb;
        return convertsToSrgb ? ClearColor.ToLinear() : ClearColor.ToVector4();
    }
}
