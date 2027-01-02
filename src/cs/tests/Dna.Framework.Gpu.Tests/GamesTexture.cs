// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class GamesTexture
{
    public static void CreateTable()
    {
        unsafe
        {
            var shared = Memory.GetSharedState<GpuState>("Gpu"u8, out _);
            shared->Textures = PoolBounded.Create<GpuTextureState>(Memory.Allocator, 1);
        }
    }

    public static GpuTexture Create(int width, int height)
    {
        CreateTable();
        var state = new GpuTextureState
        {
            Width = width,
            Height = height
        };
        unsafe
        {
            var shared = Memory.GetSharedState<GpuState>("Gpu"u8, out _);
            return new GpuTexture(shared->Textures.Add(state));
        }
    }

    public static void Destroy()
    {
        unsafe
        {
            var shared = Memory.GetSharedState<GpuState>("Gpu"u8, out _);
            shared->Textures.Destroy();
            shared->Textures = default;
        }
    }
}
