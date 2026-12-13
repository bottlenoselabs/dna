// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Gpu;

[PublicAPI]
public readonly struct GpuPipeline : IEquatable<GpuPipeline>
{
    internal GpuPipeline(nint handle)
    {
        Handle = handle;
    }

    public static bool operator ==(GpuPipeline left, GpuPipeline right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(GpuPipeline left, GpuPipeline right)
    {
        return !left.Equals(right);
    }

    public bool IsCreated => Handle != 0;

    internal nint Handle { get; }

    public bool Equals(GpuPipeline other)
    {
        return Handle == other.Handle;
    }

    public override bool Equals(object? obj)
    {
        return obj is GpuPipeline other && Equals(other);
    }

    public override int GetHashCode()
    {
        return Handle.GetHashCode();
    }

    public void Destroy()
    {
        Objects.Release(Handle);
    }
}
