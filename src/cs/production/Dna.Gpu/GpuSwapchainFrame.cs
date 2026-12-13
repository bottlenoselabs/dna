// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Gpu;

[PublicAPI]
public readonly struct GpuSwapchainFrame
{
    private readonly nint _texture;

    internal GpuSwapchainFrame(
        nint drawable,
        nint texture)
    {
        Drawable = drawable;
        _texture = texture;
    }

    public bool IsAcquired => Drawable != 0;

    public GpuTexture RenderTarget => new(_texture, isSwapchain: true);

    internal nint Drawable { get; }
}
