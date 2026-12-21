// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GpuViewport
{
    public Vector2 Position { get; init; }

    public Vector2 Size { get; init; }

    public static GpuViewport Create(GpuTexture texture)
    {
        return new GpuViewport { Size = new Vector2(texture.Width, texture.Height) };
    }
}
