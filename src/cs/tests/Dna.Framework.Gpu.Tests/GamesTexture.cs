// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal static unsafe class GamesTexture
{
    public static void CreateTable()
    {
        var shared = Memory.GetSharedState<GpuDeviceState>("GpuDevice"u8, out _);
        shared->Textures = ObjectPoolBounded.Create<GpuTextureState>(Memory.Allocator, 1);
    }

    public static GpuTexture Create(int width, int height)
    {
        CreateTable();
        var shared = Memory.GetSharedState<GpuDeviceState>("GpuDevice"u8, out _);
        var state = new GpuTextureState
        {
            Width = width,
            Height = height
        };
        return new GpuTexture(shared->Textures.Add(state));
    }

    public static void Destroy()
    {
        var shared = Memory.GetSharedState<GpuDeviceState>("GpuDevice"u8, out _);
        shared->Textures.Destroy();
        shared->Textures = default;
    }
}
