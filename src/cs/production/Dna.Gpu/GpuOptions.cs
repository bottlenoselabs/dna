// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Gpu;

[PublicAPI]
public readonly struct GpuOptions : IEquatable<GpuOptions>
{
    public Window Window { get; init; }

    public GpuFormat SwapchainFormat { get; init; }

    public static bool operator ==(GpuOptions left, GpuOptions right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(GpuOptions left, GpuOptions right)
    {
        return !left.Equals(right);
    }

    public bool Equals(GpuOptions other)
    {
        return Window == other.Window && SwapchainFormat == other.SwapchainFormat;
    }

    public override bool Equals(object? obj)
    {
        return obj is GpuOptions other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Window, SwapchainFormat);
    }
}
