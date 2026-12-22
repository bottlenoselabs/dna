// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct Pictures
{
    private const int BytesPerPixel = 4;
    private const int SheetWidth = Parts.CellSize * Parts.Count;
    private const int CharacterPixelCount = SheetWidth * Parts.CellSize;
    private const int BulletPixelCount = BulletFunctions.Width * BulletFunctions.Height;
    private const int TileSetWidth = Tiles.Size * Tiles.Count;
    private const int TileSetPixelCount = TileSetWidth * Tiles.Size;
    private const long TargetOffset = CharacterPixelCount * BytesPerPixel;
    private const long BulletOffset = TargetOffset + (CharacterPixelCount * BytesPerPixel);
    private const long TileSetOffset = BulletOffset + (BulletPixelCount * BytesPerPixel);
    private const int EffectWidth = EffectFunctions.CellSize * EffectFunctions.FrameCount;
    private const int EffectPixelCount = EffectWidth * EffectFunctions.CellSize;
    private const long FlashOffset = TileSetOffset + (TileSetPixelCount * BytesPerPixel);
    private const long SparkOffset = FlashOffset + (EffectPixelCount * BytesPerPixel);
    private const long SmokeOffset = SparkOffset + (EffectPixelCount * BytesPerPixel);
    private const long ChipOffset = SmokeOffset + (EffectPixelCount * BytesPerPixel);
    private const int ChipSize = 3;
    private const int ChipPixelCount = ChipSize * ChipSize;
    private const long HeapSize = ChipOffset + (ChipPixelCount * BytesPerPixel);
    private const int CornerSize = 3;
    private const int OutlineSize = 2;
    private const int VisorLeft = 9;
    private const int VisorTop = 4;
    private const int VisorBottom = 9;
    private const int GunLength = 8;
    private const uint Nothing = 0;

    private static readonly uint SuitColor = GetPixel(0xF2, 0xA0, 0x3D);
    private static readonly uint SuitShadeColor = GetPixel(0xC2, 0x7A, 0x26);
    private static readonly uint OutlineColor = GetPixel(0x5A, 0x32, 0x10);
    private static readonly uint TargetSuitColor = GetPixel(0xE8, 0x5D, 0x75);
    private static readonly uint TargetSuitShadeColor = GetPixel(0xB8, 0x44, 0x5A);
    private static readonly uint TargetOutlineColor = GetPixel(0x5E, 0x1B, 0x2A);
    private static readonly uint VisorColor = GetPixel(0x7F, 0xE3, 0xF0);
    private static readonly uint GunColor = GetPixel(0x4A, 0x50, 0x5C);
    private static readonly uint BulletColor = GetPixel(0xFF, 0xE9, 0xA0);
    private static readonly uint FlashColor = GetPixel(0xFF, 0xB8, 0x4D);
    private static readonly uint FlashCoreColor = GetPixel(0xFF, 0xF7, 0xDC);
    private static readonly uint SmokeColor = GetPixel(0x6B, 0x74, 0x84);
    private static readonly uint ChipColor = GetPixel(0x8A, 0x97, 0xAC);
    private static readonly uint WallColor = GetPixel(0x3A, 0x44, 0x54);
    private static readonly uint WallLitColor = GetPixel(0x4C, 0x58, 0x6B);
    private static readonly uint WallShadedColor = GetPixel(0x2B, 0x33, 0x40);
    private static readonly uint PillarColor = GetPixel(0x22, 0x29, 0x37);
    private static readonly uint PillarSeamColor = GetPixel(0x1C, 0x22, 0x2E);
    private static readonly uint BackdropColor = GetPixel(0x19, 0x1E, 0x2A);
    private static readonly uint BackdropSeamColor = GetPixel(0x14, 0x18, 0x22);

    private GpuHeap _pixels;
    private bool _isCopied;

    public GpuTexture Character { get; private set; }

    public GpuTexture Target { get; private set; }

    public GpuTexture Bullet { get; private set; }

    public GpuTexture TileSet { get; private set; }

    public GpuTexture Flash { get; private set; }

    public GpuTexture Spark { get; private set; }

    public GpuTexture Smoke { get; private set; }

    public GpuTexture Chip { get; private set; }

    public static Pictures Create()
    {
        var pixels = GpuDevice.CreateHeap(HeapSize).Value;
        WriteCharacter(
            pixels.GetSpan<uint>(0, CharacterPixelCount),
            SuitColor,
            SuitShadeColor,
            OutlineColor);
        WriteCharacter(
            pixels.GetSpan<uint>(TargetOffset, CharacterPixelCount),
            TargetSuitColor,
            TargetSuitShadeColor,
            TargetOutlineColor);
        WriteBullet(pixels.GetSpan<uint>(BulletOffset, BulletPixelCount));
        WriteTileSet(pixels.GetSpan<uint>(TileSetOffset, TileSetPixelCount));
        WriteFlash(pixels.GetSpan<uint>(FlashOffset, EffectPixelCount));
        WriteSpark(pixels.GetSpan<uint>(SparkOffset, EffectPixelCount));
        WriteSmoke(pixels.GetSpan<uint>(SmokeOffset, EffectPixelCount));
        pixels.GetSpan<uint>(ChipOffset, ChipPixelCount).Fill(ChipColor);
        return new Pictures
        {
            _pixels = pixels,
            Character = CreateTexture(SheetWidth, Parts.CellSize),
            Target = CreateTexture(SheetWidth, Parts.CellSize),
            Bullet = CreateTexture(BulletFunctions.Width, BulletFunctions.Height),
            TileSet = CreateTexture(TileSetWidth, Tiles.Size),
            Flash = CreateTexture(EffectWidth, EffectFunctions.CellSize),
            Spark = CreateTexture(EffectWidth, EffectFunctions.CellSize),
            Smoke = CreateTexture(EffectWidth, EffectFunctions.CellSize),
            Chip = CreateTexture(ChipSize, ChipSize)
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
        commands.CopyToTexture(_pixels, FlashOffset, Flash);
        commands.CopyToTexture(_pixels, SparkOffset, Spark);
        commands.CopyToTexture(_pixels, SmokeOffset, Smoke);
        commands.CopyToTexture(_pixels, ChipOffset, Chip);
        _isCopied = true;
    }

    public void Destroy()
    {
        Character.Destroy();
        Target.Destroy();
        Bullet.Destroy();
        TileSet.Destroy();
        Flash.Destroy();
        Spark.Destroy();
        Smoke.Destroy();
        Chip.Destroy();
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
        uint shadeColor,
        uint outlineColor)
    {
        for (var i = 0; i < pixels.Length; i++)
        {
            var x = i % SheetWidth;
            var part = x / Parts.CellSize;
            var size = Parts.GetSize(part);
            var width = (int)size.X;
            var height = (int)size.Y;
            var xInPart = (x % Parts.CellSize) - ((Parts.CellSize - width) / 2);
            var yInPart = (i / SheetWidth) - ((Parts.CellSize - height) / 2);
            var fillColor = GetFillColor(
                part,
                xInPart,
                yInPart,
                width,
                part is Parts.BackLeg or Parts.BackShin or Parts.BackArm ? shadeColor : suitColor);
            pixels[i] = GetBoxPixel(
                xInPart,
                yInPart,
                width,
                height,
                fillColor,
                outlineColor);
        }
    }

    private static uint GetFillColor(
        int part,
        int x,
        int y,
        int width,
        uint suitColor)
    {
        var isVisor = part == Parts.Head && x >= VisorLeft && y >= VisorTop && y < VisorBottom;
        if (isVisor)
        {
            return VisorColor;
        }

        var isGun = part == Parts.GunArm && x >= width - GunLength;
        return isGun ? GunColor : suitColor;
    }

    private static uint GetBoxPixel(
        int x,
        int y,
        int width,
        int height,
        uint fillColor,
        uint outlineColor)
    {
        var isInside = x >= 0 && y >= 0 && x < width && y < height;
        if (!isInside)
        {
            return Nothing;
        }

        var fromSide = Math.Min(x, width - 1 - x);
        var fromTopOrBottom = Math.Min(y, height - 1 - y);
        var fromCorner = fromSide + fromTopOrBottom;
        if (fromCorner < CornerSize)
        {
            return Nothing;
        }

        if (fromSide < OutlineSize || fromTopOrBottom < OutlineSize || fromCorner < CornerSize + OutlineSize)
        {
            return outlineColor;
        }

        return fillColor;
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
                Tiles.Pillar => y == 0 ? PillarSeamColor : PillarColor,
                _ => GetSlopePixel(xInTile, y, Tiles.GetSlopeHeights(tile))
            };
        }
    }

    private static void WriteFlash(Span<uint> pixels)
    {
        for (var i = 0; i < pixels.Length; i++)
        {
            var frame = i % EffectWidth / EffectFunctions.CellSize;
            var size = frame switch
            {
                0 => new Vector2(10, 8),
                1 => new Vector2(16, 12),
                2 => new Vector2(14, 8),
                _ => new Vector2(8, 4)
            };
            var middle = new Vector2(size.X / 2, EffectFunctions.CellSize / 2);
            var fromMiddle = (GetPixelInFrame(i) - middle) / (size / 2);
            pixels[i] = fromMiddle.LengthSquared() switch
            {
                < 0.4f => FlashCoreColor,
                < 1 => FlashColor,
                _ => Nothing
            };
        }
    }

    private static void WriteSpark(Span<uint> pixels)
    {
        for (var i = 0; i < pixels.Length; i++)
        {
            var frame = i % EffectWidth / EffectFunctions.CellSize;
            var innerAndOuterRadius = frame switch
            {
                0 => new Vector2(0, 4),
                1 => new Vector2(1, 6),
                2 => new Vector2(4, 8),
                _ => new Vector2(6, 8)
            };
            var fromMiddle = GetPixelInFrame(i) - new Vector2(EffectFunctions.CellSize / 2);
            var across = MathF.Abs(fromMiddle.X);
            var up = MathF.Abs(fromMiddle.Y);
            var radius = Math.Max(across, up);
            var isOnARay = across < 1 || up < 1 || across == up;
            var isInFrame = radius >= innerAndOuterRadius.X && radius < innerAndOuterRadius.Y;
            var color = frame < 2 ? FlashCoreColor : FlashColor;
            pixels[i] = isOnARay && isInFrame ? color : Nothing;
        }
    }

    private static void WriteSmoke(Span<uint> pixels)
    {
        for (var i = 0; i < pixels.Length; i++)
        {
            var frame = i % EffectWidth / EffectFunctions.CellSize;
            var radius = frame switch
            {
                0 => 3,
                1 => 5,
                2 => 4,
                _ => 2
            };
            var fromMiddle = GetPixelInFrame(i) - new Vector2(EffectFunctions.CellSize / 2);
            pixels[i] = fromMiddle.LengthSquared() < radius * radius ? SmokeColor : Nothing;
        }
    }

    private static Vector2 GetPixelInFrame(int pixel)
    {
        const float middleOfPixel = 0.5f;
        var x = pixel % EffectFunctions.CellSize;
        var y = pixel / EffectWidth;
        return new Vector2(x + middleOfPixel, y + middleOfPixel);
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
