// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly ref struct ModulesOptions
{
    public ModulesOptions()
    {
    }

    public MemoryOptions Memory { get; init; } = new();

    public JobsOptions Jobs { get; init; } = new();

    public bool HasWindow { get; init; }

    public bool HasSound { get; init; }

    public WindowOptions Window { get; init; }

    public GpuPixelFormat SwapchainFormat { get; init; } = GpuPixelFormat.Bgra8Srgb;

    public bool IsWithoutGpu { get; init; }
}
