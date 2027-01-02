// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[NotState]
public readonly struct GpuTexture
{
    internal const int BytesPerPixel = 4;

    private readonly Handle<GpuTextureState> _handle;

    internal GpuTexture(Handle<GpuTextureState> handle)
    {
        _handle = handle;
    }

    public bool IsAlive => Gpu.Textures.IsAlive && Gpu.Textures.Contains(_handle);

    public int Width => State.Width;

    public int Height => State.Height;

    public int MipmapCount => State.MipmapCount;

    public ulong GpuId => State.GpuId;

    public GpuPixelFormat Format => State.Format;

    public bool IsMultisampled => State.IsMultisampled;

    internal bool IsNone => _handle.IsNone;

    internal ref GpuTextureState State
    {
        get
        {
            if (!IsAlive)
            {
                Checks.Fail("A GpuTexture was used after it was destroyed, or before it was made."u8);
                return ref Unsafe.NullRef<GpuTextureState>();
            }

            return ref Gpu.Textures.Get(_handle);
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

        var created = Gpu.CreateTexture(options);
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
        if (state.Format == GpuPixelFormat.Rgba16Float)
        {
            Checks.Fail("ReadPixels doesn't work with GpuPixelFormat.Rgba16Float: draw the texture to one with 8 bits a color, and read that."u8);
            return;
        }

        if (state.IsMultisampled)
        {
            Checks.Fail("ReadPixels doesn't work with a multisampled texture: read the ResolveTarget."u8);
            return;
        }

        var length = (long)state.Width * state.Height * BytesPerPixel;
        if (destination.Length < length)
        {
            Checks.Fail("A texture's {0} bytes of pixels don't fit in the {1} bytes that they were read into."u8, length, destination.Length);
            return;
        }

        if (!Gpu.CheckInGame())
        {
            return;
        }

        GpuBackend.ReadPixels(state, destination);
    }

    public void Destroy()
    {
        if (IsAlive && !State.IsSwapchain && Gpu.CheckInGame() && Gpu.Remove(Gpu.Textures, _handle, out var state))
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
            Format = GpuPixelFormat.Rgba8Srgb
        };
        return CreateFromPixels(cooked.Pixels, options);
    }
}
