// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public struct GpuSharedTextures
{
    public const int Count = 6;
    internal const GpuFormat Format = GpuFormat.Bgra8Srgb;

    private ArrayBounded<GpuTexture> _textures;
    private uint _port;

    public static bool IsSupported => TargetPlatform.IsMacOS && GpuDevice.IsInitialized && GpuDevice.Api == GpuApi.Metal;

    public readonly bool IsAlive => _textures.IsAlive;

    public readonly GpuTexture this[int index] => _textures[index];

    public static Result Create(
        int width,
        int height,
        out GpuSharedTextures shared)
    {
        shared = default;
        if (!TargetPlatform.IsMacOS || !IsSupported)
        {
            return new Error(ErrorCode.NotSupported, "Textures can only be shared between programs on a Mac that has a GPU."u8);
        }

        var surface = SharedSurfaces.Create(
            width,
            height,
            Count);
        return shared.Open(surface, surface == 0 ? 0 : SharedSurfaces.CreatePort(surface));
    }

    public readonly bool LendToNextProgram()
    {
        return TargetPlatform.IsMacOS && IsAlive && SharedSurfaces.LendToNextProgram(_port);
    }

    public static void StopLending()
    {
        if (TargetPlatform.IsMacOS)
        {
            _ = SharedSurfaces.LendToNextProgram(0);
        }
    }

    public void Destroy()
    {
        if (!IsAlive)
        {
            return;
        }

        foreach (ref readonly var texture in _textures.AsSpan())
        {
            texture.Destroy();
        }

        if (TargetPlatform.IsMacOS)
        {
            SharedSurfaces.DestroyPort(_port);
        }

        _textures.Destroy();
        this = default;
    }

    internal static Result OpenLent(out GpuSharedTextures shared)
    {
        shared = default;
        if (!TargetPlatform.IsMacOS || !IsSupported)
        {
            return new Error(ErrorCode.NotSupported, "Textures can only be shared between programs on a Mac that has a GPU."u8);
        }

        var port = SharedSurfaces.GetLent();
        return port == 0
            ? new Error(ErrorCode.NotFound, "The program that started the game lent it no textures."u8)
            : shared.Open(SharedSurfaces.FindByPort(port), port);
    }

    private Result Open(nint surface, uint port)
    {
        if (!TargetPlatform.IsMacOS)
        {
            return new Error(ErrorCode.NotSupported, "Textures can only be shared between programs on a Mac."u8);
        }

        _textures = ArrayBounded.Create<GpuTexture>(Memory.Allocator, Count);
        if (surface == 0 || port == 0 || !IsAlive)
        {
            _textures.Destroy();
            this = default;
            Objects.Release(surface);
            SharedSurfaces.DestroyPort(port);
            return new Error(ErrorCode.NativeFunctionFailed, "macOS couldn't share textures between programs."u8);
        }

        _port = port;
        var options = new GpuTextureOptions
        {
            Width = (int)SharedSurfaces.GetWidth(surface),
            Height = (int)SharedSurfaces.GetHeight(surface),
            Format = Format
        };
        for (var i = 0; i < Count; i++)
        {
            var created = GpuDevice.CreateSharedTexture(
                options,
                surface,
                i);
            if (created.IsError)
            {
                Objects.Release(surface);
                Destroy();
                return created.Error;
            }

            _ = _textures.Add(created.Value);
        }

        Objects.Release(surface);
        return Result.Success;
    }
}
