// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Bricks;

internal static class ImagePixels
{
    private const int GlowSize = 48;
    private const float GlowAlpha = 0.45f;
    private const float TrailAlpha = 0.35f;
    private const float FlashAlpha = 0.9f;
    private const float LitEdge = 1.35f;
    private const float DarkEdge = 0.6f;

    private static readonly Vector3 BallColor = new(1, 0.95f, 0.8f);
    private static readonly Vector3 GlowColor = new(1, 0.75f, 0.35f);
    private static readonly Vector3 BatColor = new(0.65f, 0.7f, 0.74f);
    private static readonly Vector3 WallColor = new(0.32f, 0.36f, 0.5f);
    private static readonly Vector3 BackdropColor = new(0.07f, 0.08f, 0.14f);

    public static (int Width, int Height) GetSize(Image image)
    {
        return image switch
        {
            Image.Tiles => (Room.TileCount * Room.TileSize, Room.TileSize),
            Image.Bricks => (BrickFunctions.RowCount * BrickFunctions.Width, BrickFunctions.Height),
            Image.Bat => (BatFunctions.Width, BatFunctions.Height),
            Image.Ball => (BallFunctions.Size, BallFunctions.Size),
            Image.Glow => (GlowSize, GlowSize),
            Image.Trail => (EffectFunctions.FrameCount * BallFunctions.Size, BallFunctions.Size),
            _ => (EffectFunctions.FrameCount * BrickFunctions.Width, BrickFunctions.Height)
        };
    }

    public static void Write(Image image, Span<uint> pixels)
    {
        var (width, _) = GetSize(image);
        for (var i = 0; i < pixels.Length; i++)
        {
            var x = i % width;
            var y = i / width;
            pixels[i] = image switch
            {
                Image.Tiles => GetTilePixel(x, y),
                Image.Bricks => GetBrickPixel(x, y),
                Image.Bat => GetBlockPixel(BatColor, x, y, BatFunctions.Width, BatFunctions.Height),
                Image.Ball => GetBallPixel(x, y),
                Image.Glow => GetGlowPixel(x, y),
                Image.Trail => GetTrailPixel(x, y),
                _ => GetFlashPixel(x)
            };
        }
    }

    private static uint GetTilePixel(int x, int y)
    {
        var isWall = x >= Room.TileSize;
        if (isWall)
        {
            return GetBlockPixel(WallColor, x - Room.TileSize, y, Room.TileSize, Room.TileSize);
        }

        const int checkSize = Room.TileSize / 2;
        var isLight = ((x / checkSize) + (y / checkSize)) % 2 == 0;
        return ToPixel(isLight ? BackdropColor * LitEdge : BackdropColor, 1);
    }

    private static uint GetBrickPixel(int x, int y)
    {
        var color = GetBrickColor(x / BrickFunctions.Width);
        return GetBlockPixel(color, x % BrickFunctions.Width, y, BrickFunctions.Width, BrickFunctions.Height);
    }

    private static Vector3 GetBrickColor(int brickRow)
    {
        return brickRow switch
        {
            0 => new Vector3(0.72f, 0.25f, 0.3f),
            1 => new Vector3(0.73f, 0.45f, 0.22f),
            2 => new Vector3(0.72f, 0.64f, 0.25f),
            3 => new Vector3(0.3f, 0.62f, 0.36f),
            4 => new Vector3(0.25f, 0.5f, 0.72f),
            _ => new Vector3(0.5f, 0.36f, 0.7f)
        };
    }

    private static uint GetBlockPixel(
        Vector3 color,
        int x,
        int y,
        int width,
        int height)
    {
        var isLit = x == 0 || y == 0;
        var isDark = x == width - 1 || y == height - 1;
        var shade = isDark ? DarkEdge : isLit ? LitEdge : 1;
        return ToPixel(color * shade, 1);
    }

    private static uint GetBallPixel(int x, int y)
    {
        var distanceSquared = GetFractionFromMiddle(x, y, BallFunctions.Size).LengthSquared();
        return distanceSquared > 1 ? 0 : ToPixel(BallColor, 1);
    }

    private static uint GetGlowPixel(int x, int y)
    {
        var distanceSquared = GetFractionFromMiddle(x, y, GlowSize).LengthSquared();
        var falloff = Math.Max(0, 1 - distanceSquared);
        return ToPixel(GlowColor, GlowAlpha * falloff * falloff);
    }

    private static uint GetTrailPixel(int x, int y)
    {
        var left = GetShareLeft(x / BallFunctions.Size);
        var distanceSquared = GetFractionFromMiddle(x % BallFunctions.Size, y, BallFunctions.Size).LengthSquared();
        return distanceSquared > left ? 0 : ToPixel(GlowColor, TrailAlpha * left);
    }

    private static uint GetFlashPixel(int x)
    {
        var left = GetShareLeft(x / BrickFunctions.Width);
        return ToPixel(Vector3.One, FlashAlpha * left * left);
    }

    private static float GetShareLeft(int frame)
    {
        return 1 - ((float)frame / EffectFunctions.FrameCount);
    }

    private static Vector2 GetFractionFromMiddle(
        int x,
        int y,
        int size)
    {
        var radius = size / 2f;
        var middleOfPixel = new Vector2(x + 0.5f, y + 0.5f);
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
