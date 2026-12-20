// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct Pictures
{
    private const int BytesPerPixel = 4;
    private const int CharacterPixelCount = CharacterFunctions.Width * CharacterFunctions.Height;
    private const int BulletPixelCount = BulletFunctions.Width * BulletFunctions.Height;
    private const int TileSetWidth = Tiles.Size * Tiles.Count;
    private const int TileSetPixelCount = TileSetWidth * Tiles.Size;
    private const long TargetOffset = CharacterPixelCount * BytesPerPixel;
    private const long BulletOffset = TargetOffset + (CharacterPixelCount * BytesPerPixel);
    private const long TileSetOffset = BulletOffset + (BulletPixelCount * BytesPerPixel);
    private const long HeapSize = TileSetOffset + (TileSetPixelCount * BytesPerPixel);
    private const int CornerSize = 4;
    private const int OutlineSize = 2;
    private const int VisorLeft = 12;
    private const int VisorTop = 8;
    private const int VisorBottom = 16;
    private const uint Nothing = 0;

    private static readonly uint SuitColor = GetPixel(0xF2, 0xA0, 0x3D);
    private static readonly uint OutlineColor = GetPixel(0x5A, 0x32, 0x10);
    private static readonly uint TargetSuitColor = GetPixel(0xE8, 0x5D, 0x75);
    private static readonly uint TargetOutlineColor = GetPixel(0x5E, 0x1B, 0x2A);
    private static readonly uint VisorColor = GetPixel(0x7F, 0xE3, 0xF0);
    private static readonly uint BulletColor = GetPixel(0xFF, 0xE9, 0xA0);
    private static readonly uint WallColor = GetPixel(0x3A, 0x44, 0x54);
    private static readonly uint WallLitColor = GetPixel(0x4C, 0x58, 0x6B);
    private static readonly uint WallShadedColor = GetPixel(0x2B, 0x33, 0x40);
    private static readonly uint BackdropColor = GetPixel(0x19, 0x1E, 0x2A);
    private static readonly uint BackdropSeamColor = GetPixel(0x14, 0x18, 0x22);

    private GpuHeap _pixels;
    private bool _isCopied;

    public GpuTexture Character { get; private set; }

    public GpuTexture Target { get; private set; }

    public GpuTexture Bullet { get; private set; }

    public GpuTexture TileSet { get; private set; }

    public static Pictures Create()
    {
        var pixels = GpuDevice.CreateHeap(HeapSize).Value;
        WriteCharacter(pixels.GetSpan<uint>(0, CharacterPixelCount), SuitColor, OutlineColor);
        WriteCharacter(pixels.GetSpan<uint>(TargetOffset, CharacterPixelCount), TargetSuitColor, TargetOutlineColor);
        WriteBullet(pixels.GetSpan<uint>(BulletOffset, BulletPixelCount));
        WriteTileSet(pixels.GetSpan<uint>(TileSetOffset, TileSetPixelCount));
        return new Pictures
        {
            _pixels = pixels,
            Character = CreateTexture(CharacterFunctions.Width, CharacterFunctions.Height),
            Target = CreateTexture(CharacterFunctions.Width, CharacterFunctions.Height),
            Bullet = CreateTexture(BulletFunctions.Width, BulletFunctions.Height),
            TileSet = CreateTexture(TileSetWidth, Tiles.Size)
        };
    }

    public void CopyOnce(GpuCommands commands)
    {
        if (_isCopied)
        {
            return;
        }

        commands.CopyToTexture(_pixels, 0, Character);
        commands.CopyToTexture(_pixels, TargetOffset, Target);
        commands.CopyToTexture(_pixels, BulletOffset, Bullet);
        commands.CopyToTexture(_pixels, TileSetOffset, TileSet);
        _isCopied = true;
    }

    public void Destroy()
    {
        Character.Destroy();
        Target.Destroy();
        Bullet.Destroy();
        TileSet.Destroy();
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

    private static void WriteCharacter(
        Span<uint> pixels,
        uint suitColor,
        uint outlineColor)
    {
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = GetCharacterPixel(
                i % CharacterFunctions.Width,
                i / CharacterFunctions.Width,
                suitColor,
                outlineColor);
        }
    }

    private static uint GetCharacterPixel(
        int x,
        int y,
        uint suitColor,
        uint outlineColor)
    {
        var fromSide = Math.Min(x, CharacterFunctions.Width - 1 - x);
        var fromTopOrBottom = Math.Min(y, CharacterFunctions.Height - 1 - y);
        var fromCorner = fromSide + fromTopOrBottom;
        if (fromCorner < CornerSize)
        {
            return Nothing;
        }

        if (fromSide < OutlineSize || fromTopOrBottom < OutlineSize || fromCorner < CornerSize + OutlineSize)
        {
            return outlineColor;
        }

        var isVisor = x >= VisorLeft && y >= VisorTop && y < VisorBottom;
        return isVisor ? VisorColor : suitColor;
    }

    private static void WriteBullet(Span<uint> pixels)
    {
        for (var i = 0; i < pixels.Length; i++)
        {
            var x = i % BulletFunctions.Width;
            var y = i / BulletFunctions.Width;
            var isAtAnEnd = x == 0 || x == BulletFunctions.Width - 1;
            var isAtAnEdge = y == 0 || y == BulletFunctions.Height - 1;
            pixels[i] = isAtAnEnd && isAtAnEdge ? Nothing : BulletColor;
        }
    }

    private static void WriteTileSet(Span<uint> pixels)
    {
        for (var i = 0; i < pixels.Length; i++)
        {
            var x = i % TileSetWidth;
            var y = i / TileSetWidth;
            var tile = (x / Tiles.Size) + 1;
            var xInTile = x % Tiles.Size;
            pixels[i] = tile switch
            {
                Tiles.Wall => GetWallPixel(xInTile, y),
                Tiles.Backdrop => GetBackdropPixel(xInTile, y),
                _ => GetSlopePixel(xInTile, y, Tiles.GetSlopeHeights(tile))
            };
        }
    }

    private static uint GetWallPixel(int x, int y)
    {
        const int last = Tiles.Size - 1;
        if (x == 0 || y == 0)
        {
            return WallLitColor;
        }

        return x == last || y == last ? WallShadedColor : WallColor;
    }

    private static uint GetSlopePixel(
        int x,
        int y,
        Vector2 leftAndRightHeights)
    {
        const float litThickness = 1.5f;
        var fractionAcross = (x + 0.5f) / Tiles.Size;
        var surfaceHeight = leftAndRightHeights.X + ((leftAndRightHeights.Y - leftAndRightHeights.X) * fractionAcross);
        var pixelHeight = Tiles.Size - y - 0.5f;
        if (pixelHeight >= surfaceHeight)
        {
            return Nothing;
        }

        return surfaceHeight - pixelHeight < litThickness ? WallLitColor : WallColor;
    }

    private static uint GetBackdropPixel(int x, int y)
    {
        return x == 0 || y == 0 ? BackdropSeamColor : BackdropColor;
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
