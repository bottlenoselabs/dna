// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Gpu;

[PublicAPI]
public readonly struct GpuPipeline
{
    internal GpuPipeline(nint handle)
    {
        Handle = handle;
    }

    public bool IsCreated => Handle != 0;

    internal nint Handle { get; }

    public void Destroy()
    {
        Objects.Release(Handle);
    }
}
