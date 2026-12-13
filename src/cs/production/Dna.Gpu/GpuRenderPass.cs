// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Gpu;

[PublicAPI]
[AllowCopy]
public readonly struct GpuRenderPass : IEquatable<GpuRenderPass>
{
    public GpuTexture ColorTarget { get; init; }

    public Vector4 ClearColor { get; init; }

    public static bool operator ==(GpuRenderPass left, GpuRenderPass right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(GpuRenderPass left, GpuRenderPass right)
    {
        return !left.Equals(right);
    }

    public bool Equals(GpuRenderPass other)
    {
        return ColorTarget == other.ColorTarget && ClearColor == other.ClearColor;
    }

    public override bool Equals(object? obj)
    {
        return obj is GpuRenderPass other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(ColorTarget, ClearColor);
    }
}
