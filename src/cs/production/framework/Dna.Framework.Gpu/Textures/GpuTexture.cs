// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[NotState]
public readonly struct GpuTexture
{
    internal const int BytesPerPixel = 4;

    private readonly Id<GpuTextureState> _id;

    internal GpuTexture(Id<GpuTextureState> id)
    {
        _id = id;
    }

    public bool IsAlive => GpuDevice.Textures.IsAlive && GpuDevice.Textures.Contains(_id);

    public int Width => State.Width;

    public int Height => State.Height;

    public int MipmapCount => State.MipmapCount;

    public ulong GpuId => State.GpuId;

    public GpuFormat Format => State.Format;

    internal bool IsNone => _id.IsNone;

    internal ref GpuTextureState State
    {
        get
        {
            if (!IsAlive)
            {
                Checks.Fail("A GpuTexture was used after it was destroyed, or before it was made."u8);
                return ref Unsafe.NullRef<GpuTextureState>();
            }

            return ref GpuDevice.Textures.Get(_id);
        }
    }

    public static Result<GpuTexture> CreateFromPixels(ReadOnlySpan<byte> pixels, in GpuTextureOptions options)
    {
        if (options.HasMipmaps)
        {
            return new Error(ErrorCode.NotSupported, "A texture that's made from pixels can't have mipmaps."u8);
        }

        var length = (long)options.Width * options.Height * BytesPerPixel;
        if (pixels.Length != length)
        {
            return Error.Create(ErrorCode.OutOfRange, "A texture of {0} × {1} pixels has {2} bytes of them, not {3}."u8, options.Width, options.Height, length, pixels.Length);
        }

        var created = GpuDevice.CreateTexture(options);
        if (created.IsError)
        {
            return created.Error;
        }

        var copied = GpuTexturePixels.Copy(pixels, created.Value);
        if (copied.IsError)
        {
            created.Value.Destroy();
            return copied.Error;
        }

        return created.Value;
    }

    public static Result<GpuTexture> ReadFromFile(StringSpan path)
    {
        var file = Assets.Open(path);
        var read = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        if (read.IsError)
        {
            return read.Error;
        }

        var bytes = block.IsEmpty ? default : block.Bytes;
        var created = CreateFromCooked(path, bytes);
        if (!created.IsError)
        {
            GpuTextureReloads.Add(created.Value, path, bytes);
        }

        Memory.Allocator.Free(block);
        return created.IsError ? created.Error : created.Value;
    }

    public void ReadPixels(Span<byte> destination)
    {
        ref var state = ref State;
        var length = (long)state.Width * state.Height * BytesPerPixel;
        if (destination.Length < length)
        {
            Checks.Fail("A texture's {0} bytes of pixels don't fit in the {1} bytes that they were read into."u8, length, destination.Length);
            return;
        }

        if (!GpuDevice.CheckInGame())
        {
            return;
        }

        GpuBackend.ReadPixels(state, destination);
    }

    public void Destroy()
    {
        if (IsAlive && !State.IsSwapchain && GpuDevice.CheckInGame() && GpuDevice.Remove(GpuDevice.Textures, _id, out var state))
        {
            GpuBackend.DestroyTexture(state);
        }
    }

    private static Result<GpuTexture> CreateFromCooked(StringSpan path, ReadOnlySpan<byte> bytes)
    {
        if (!CookedTexture.TryRead(bytes, out var cooked))
        {
            return Error.Create(ErrorCode.FileDamaged, "The texture '{0}' isn't one that Assetyard cooked."u8, path);
        }

        var options = new GpuTextureOptions
        {
            Width = cooked.Width,
            Height = cooked.Height,
            Format = GpuFormat.Rgba8Srgb
        };
        return CreateFromPixels(cooked.Pixels, options);
    }
}
