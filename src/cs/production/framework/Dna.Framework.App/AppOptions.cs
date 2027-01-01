// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly ref struct AppOptions
{
    public AppOptions()
    {
    }

    public required StringSpan Id { get; init; }

    public StringSpan Version { get; init; }

    public MemoryOptions Memory { get; init; } = new();

    public JobsOptions Jobs { get; init; } = new();

    public bool HasWindow { get; init; } = true;

    public StringSpan Title { get; init; } = "Game"u8;

    public int Width { get; init; } = 1280;

    public int Height { get; init; } = 720;

    public GpuPixelFormat SwapchainFormat { get; init; } = GpuPixelFormat.Bgra8Srgb;

    public long FrameMemoryGpuBytes { get; init; } = MemoryAllocatorLinearGpu.DefaultBytes;

    public TimeSpan FrameTimeBudget { get; init; }

    public AppAutomationOptions Automation { get; init; } = new();
}
