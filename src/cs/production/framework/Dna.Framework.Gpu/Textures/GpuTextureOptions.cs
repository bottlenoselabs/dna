// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GpuTextureOptions
{
    public int Width { get; init; }

    public int Height { get; init; }

    public GpuPixelFormat Format { get; init; }

    public bool HasMipmaps { get; init; }

    public bool IsWrittenByShaders { get; init; }

    internal bool IsMultisampled { get; init; }
}
