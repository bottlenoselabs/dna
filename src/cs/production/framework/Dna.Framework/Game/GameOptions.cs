// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly ref struct GameOptions
{
    public GameOptions()
    {
    }

    public required ReadOnlySpan<byte> Id { get; init; }

    public ReadOnlySpan<byte> Version { get; init; }

    public MemoryOptions Memory { get; init; } = new();

    public JobsOptions Jobs { get; init; } = new();

    public bool HasWindow { get; init; } = true;

    public ReadOnlySpan<byte> Title { get; init; } = "Game"u8;

    public int Width { get; init; } = 1280;

    public int Height { get; init; } = 720;

    public GpuFormat SwapchainFormat { get; init; } = GpuFormat.Bgra8Srgb;

    public TimeSpan FrameTimeBudget { get; init; }

    public GameAutomationOptions Automation { get; init; } = new();
}
