// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct Pictures
{
    private const int WallSize = 4;
    private const int BytesPerPixel = 4;
    private const int CharacterPixelCount = Characters.Width * Characters.Height;
    private const int BulletPixelCount = Bullets.Width * Bullets.Height;
    private const int WallPixelCount = WallSize * WallSize;
    private const long BulletOffset = CharacterPixelCount * BytesPerPixel;
    private const long WallOffset = BulletOffset + (BulletPixelCount * BytesPerPixel);
    private const long HeapSize = WallOffset + (WallPixelCount * BytesPerPixel);
    private const int CornerSize = 4;
    private const int OutlineSize = 2;
    private const int VisorLeft = 12;
    private const int VisorTop = 8;
    private const int VisorBottom = 16;
    private const uint Nothing = 0;

    private static readonly uint SuitColor = GetPixel(0xF2, 0xA0, 0x3D);
    private static readonly uint OutlineColor = GetPixel(0x5A, 0x32, 0x10);
    private static readonly uint VisorColor = GetPixel(0x7F, 0xE3, 0xF0);
    private static readonly uint BulletColor = GetPixel(0xFF, 0xE9, 0xA0);
    private static readonly uint WallColor = GetPixel(0x3A, 0x44, 0x54);

    private GpuHeap _pixels;
    private bool _isCopied;

    public GpuTexture Character { get; private set; }

    public GpuTexture Bullet { get; private set; }

    public GpuTexture Wall { get; private set; }

    public static Pictures Create()
    {
        var pixels = GpuDevice.CreateHeap(HeapSize).Value;
        WriteCharacter(pixels.GetSpan<uint>(0, CharacterPixelCount));
        WriteBullet(pixels.GetSpan<uint>(BulletOffset, BulletPixelCount));
        pixels.GetSpan<uint>(WallOffset, WallPixelCount).Fill(WallColor);
        return new Pictures
        {
            _pixels = pixels,
            Character = CreateTexture(Characters.Width, Characters.Height),
            Bullet = CreateTexture(Bullets.Width, Bullets.Height),
            Wall = CreateTexture(WallSize, WallSize)
        };
    }

    public void CopyOnce(GpuCommands commands)
    {
        if (_isCopied)
        {
            return;
        }

        commands.CopyToTexture(_pixels, 0, Character);
        commands.CopyToTexture(_pixels, BulletOffset, Bullet);
        commands.CopyToTexture(_pixels, WallOffset, Wall);
        _isCopied = true;
    }

    public void Destroy()
    {
        Character.Destroy();
        Bullet.Destroy();
        Wall.Destroy();
        _pixels.Destroy();
    }

    private static GpuTexture CreateTexture(int width, int height)
    {
        var textureOptions = new GpuTextureOptions
        {
            Width = width,
            Height = height,
            Format = GpuFormat.Rgba8Srgb
        };
        return GpuDevice.CreateTexture(textureOptions).Value;
    }

    private static void WriteCharacter(Span<uint> pixels)
    {
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = GetCharacterPixel(i % Characters.Width, i / Characters.Width);
        }
    }

    private static uint GetCharacterPixel(int x, int y)
    {
        var fromSide = Math.Min(x, Characters.Width - 1 - x);
        var fromTopOrBottom = Math.Min(y, Characters.Height - 1 - y);
        var fromCorner = fromSide + fromTopOrBottom;
        if (fromCorner < CornerSize)
        {
            return Nothing;
        }

        if (fromSide < OutlineSize || fromTopOrBottom < OutlineSize || fromCorner < CornerSize + OutlineSize)
        {
            return OutlineColor;
        }

        var isVisor = x >= VisorLeft && y >= VisorTop && y < VisorBottom;
        return isVisor ? VisorColor : SuitColor;
    }

    private static void WriteBullet(Span<uint> pixels)
    {
        for (var i = 0; i < pixels.Length; i++)
        {
            var x = i % Bullets.Width;
            var y = i / Bullets.Width;
            var isAtAnEnd = x == 0 || x == Bullets.Width - 1;
            var isAtAnEdge = y == 0 || y == Bullets.Height - 1;
            pixels[i] = isAtAnEnd && isAtAnEdge ? Nothing : BulletColor;
        }
    }

    private static uint GetPixel(
        uint red,
        uint green,
        uint blue)
    {
        const uint opaque = byte.MaxValue;
        return (opaque << 24) | (blue << 16) | (green << 8) | red;
    }
}
