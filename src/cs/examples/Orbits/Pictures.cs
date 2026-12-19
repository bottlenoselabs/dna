// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Orbits;

internal struct Pictures
{
    public const int DiscCount = 6;

    private const int DiscSize = 32;
    private const int GlowSize = 64;
    private const int BytesPerPixel = 4;
    private const long DiscBytes = DiscSize * DiscSize * BytesPerPixel;
    private const long GlowOffset = DiscCount * DiscBytes;
    private const long HeapSize = GlowOffset + (GlowSize * GlowSize * BytesPerPixel);
    private const float DarkestAtTheEdge = 0.45f;
    private const float GlowAlpha = 0.5f;

    private static readonly Vector3 GlowColor = new(1, 0.85f, 0.45f);

    private GpuHeap _pixels;
    private ArrayFixed<GpuTexture> _discs;
    private bool _isCopied;

    public GpuTexture Glow { get; private set; }

    public static Pictures Create()
    {
        var pixels = GpuDevice.CreateHeap(HeapSize).Value;
        var discs = ArrayFixed.Create<GpuTexture>(Memory.Allocator, DiscCount);
        for (var disc = 0; disc < DiscCount; disc++)
        {
            WriteDisc(pixels.GetSpan<uint>(disc * DiscBytes, DiscSize * DiscSize), GetDiscColor(disc));
            _ = discs.Add(CreateTexture(DiscSize));
        }

        WriteGlow(pixels.GetSpan<uint>(GlowOffset, GlowSize * GlowSize));
        return new Pictures
        {
            _pixels = pixels,
            _discs = discs,
            Glow = CreateTexture(GlowSize)
        };
    }

    public readonly GpuTexture GetDisc(int disc)
    {
        return _discs[disc % DiscCount];
    }

    public void CopyOnce(GpuCommands commands)
    {
        if (_isCopied)
        {
            return;
        }

        for (var disc = 0; disc < DiscCount; disc++)
        {
            commands.CopyToTexture(_pixels, disc * DiscBytes, _discs[disc]);
        }

        commands.CopyToTexture(_pixels, GlowOffset, Glow);
        _isCopied = true;
    }

    public void Destroy()
    {
        foreach (var disc in _discs)
        {
            disc.Destroy();
        }

        Glow.Destroy();
        _discs.Destroy();
        _pixels.Destroy();
    }

    private static GpuTexture CreateTexture(int size)
    {
        var textureOptions = new GpuTextureOptions
        {
            Width = size,
            Height = size,
            Format = GpuFormat.Rgba8Srgb
        };
        return GpuDevice.CreateTexture(textureOptions).Value;
    }

    private static Vector3 GetDiscColor(int disc)
    {
        return disc switch
        {
            0 => new Vector3(1, 0.86f, 0.3f),
            1 => new Vector3(0.35f, 0.6f, 1),
            2 => new Vector3(0.95f, 0.45f, 0.3f),
            3 => new Vector3(0.45f, 0.85f, 0.55f),
            4 => new Vector3(0.8f, 0.8f, 0.85f),
            _ => new Vector3(0.75f, 0.5f, 0.9f)
        };
    }

    private static void WriteDisc(Span<uint> pixels, Vector3 color)
    {
        for (var i = 0; i < pixels.Length; i++)
        {
            var fromMiddle = GetFractionFromMiddle(i, DiscSize);
            var distanceSquared = fromMiddle.LengthSquared();
            var shade = 1 - (DarkestAtTheEdge * distanceSquared);
            pixels[i] = distanceSquared > 1 ? 0 : ToPixel(color * shade, 1);
        }
    }

    private static void WriteGlow(Span<uint> pixels)
    {
        for (var i = 0; i < pixels.Length; i++)
        {
            var fromMiddle = GetFractionFromMiddle(i, GlowSize);
            var falloff = Math.Max(0, 1 - fromMiddle.LengthSquared());
            pixels[i] = ToPixel(GlowColor, GlowAlpha * falloff * falloff);
        }
    }

    private static Vector2 GetFractionFromMiddle(int pixel, int size)
    {
        var radius = size / 2f;
        var middleOfPixel = new Vector2((pixel % size) + 0.5f, (pixel / size) + 0.5f);
        return (middleOfPixel - new Vector2(radius)) / radius;
    }

    private static uint ToPixel(Vector3 color, float alpha)
    {
        var red = (uint)(color.X * byte.MaxValue);
        var green = (uint)(color.Y * byte.MaxValue);
        var blue = (uint)(color.Z * byte.MaxValue);
        var opacity = (uint)(alpha * byte.MaxValue);
        return (opacity << 24) | (blue << 16) | (green << 8) | red;
    }
}
