// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class SurfaceFunctions
{
    public const int MostSurfaces = 64;

    private const int MostLinks = 1024;
    private const int MostHeightsInAColumn = 32;
    private const float LiftToWalk = 6;
    private const float LiftToStand = 2;
    private const float UnitsBesideALedge = 16;
    private const float UnitsOntoASurface = 8;
    private const float HighestStepUp = 12;

    private static readonly Vector2 HalfSizeToFit = CharacterFunctions.HalfSize - Vector2.One;

    public static Routes CreateRoutes(in Map map)
    {
        return new Routes
        {
            Surfaces = ArrayFixed.Create<Surface>(Memory.Allocator, MostSurfaces),
            Links = ArrayFixed.Create<SurfaceLink>(Memory.Allocator, MostLinks),
            Heights = ArrayFixed.Create<float>(Memory.Allocator, MostSurfaces * map.ColumnCount),
            ColumnCount = map.ColumnCount,
            HalfSizeOfArena = MapFunctions.GetSize(map) / 2
        };
    }

    public static void AddRoutes(
        in Routes routes,
        ReadOnlySpan<Aabb> blocks,
        ReadOnlySpan<Slope> slopes,
        in CollisionLevel level)
    {
        for (var i = 0; i < routes.Heights.Capacity; i++)
        {
            _ = routes.Heights.Add(0);
        }

        _ = routes.Surfaces.Add(default);
        _ = routes.Links.Add(default);
        AddSurfaces(
            routes,
            blocks,
            slopes,
            level);
        AddLinks(routes, level);
        if (routes.Surfaces.Count == MostSurfaces || routes.Links.Count > MostLinks - 2)
        {
            Log.Warning("Enemies know {0} surfaces and {1} links between them at most, and the arena has as many or more, so they may not find every way."u8, MostSurfaces - 1, MostLinks - 1);
        }
    }

    public static int Find(in Routes routes, Vector2 feet)
    {
        var surfaces = routes.Surfaces.AsSpan();
        var highest = 0;
        var highestHeight = 0f;
        for (var i = 1; i < surfaces.Length; i++)
        {
            var isOver = feet.X >= surfaces[i].Left - CharacterFunctions.HalfSize.X
                && feet.X <= surfaces[i].Right + CharacterFunctions.HalfSize.X;
            if (!isOver)
            {
                continue;
            }

            var height = GetHeight(routes, i, feet.X);
            var isUnderFeet = height <= feet.Y + HighestStepUp;
            if (isUnderFeet && (highest == 0 || height > highestHeight))
            {
                highest = i;
                highestHeight = height;
            }
        }

        return highest;
    }

    private static float GetHeight(
        in Routes routes,
        int surface,
        float x)
    {
        ref readonly var ends = ref routes.Surfaces[surface];
        var firstColumn = GetColumn(routes, ends.Left);
        var lastColumn = GetColumn(routes, ends.Right) - 1;
        var column = Math.Clamp(GetColumn(routes, x), firstColumn, lastColumn);
        return routes.Heights[(surface * routes.ColumnCount) + column];
    }

    private static int GetColumn(in Routes routes, float x)
    {
        return (int)MathF.Floor((x + routes.HalfSizeOfArena.X) / Tiles.Size);
    }

    private static void AddSurfaces(
        in Routes routes,
        ReadOnlySpan<Aabb> blocks,
        ReadOnlySpan<Slope> slopes,
        in CollisionLevel level)
    {
        Span<float> heights = stackalloc float[MostHeightsInAColumn];
        for (var column = 0; column < routes.ColumnCount; column++)
        {
            var left = (column * Tiles.Size) - routes.HalfSizeOfArena.X;
            var middle = left + (Tiles.Size / 2f);
            var heightCount = GetHeights(
                blocks,
                slopes,
                middle,
                heights);
            foreach (var height in heights[..heightCount])
            {
                var ground = new Vector2(middle, height);
                if (CanStand(routes, level, ground))
                {
                    AddGround(
                        routes,
                        level,
                        column,
                        ground);
                }
            }
        }
    }

    private static int GetHeights(
        ReadOnlySpan<Aabb> blocks,
        ReadOnlySpan<Slope> slopes,
        float x,
        Span<float> heights)
    {
        var count = 0;
        foreach (ref readonly var block in blocks)
        {
            if (x > block.Minimum.X && x < block.Maximum.X && count < heights.Length)
            {
                heights[count] = block.Maximum.Y;
                count++;
            }
        }

        foreach (ref readonly var slope in slopes)
        {
            if (x > slope.Box.Minimum.X && x < slope.Box.Maximum.X && count < heights.Length)
            {
                var size = slope.Box.Maximum - slope.Box.Minimum;
                var fromTheLowEnd = slope.IsRisingRight ? x - slope.Box.Minimum.X : slope.Box.Maximum.X - x;
                heights[count] = slope.Box.Minimum.Y + (size.Y * fromTheLowEnd / size.X);
                count++;
            }
        }

        return count;
    }

    private static bool CanStand(
        in Routes routes,
        in CollisionLevel level,
        Vector2 ground)
    {
        var halfSize = new Vector2(1, HalfSizeToFit.Y);
        var center = ground + new Vector2(0, halfSize.Y + LiftToStand);
        var isInArena = center.Y + halfSize.Y < routes.HalfSizeOfArena.Y;
        return isInArena && !level.OverlapsBox(center, halfSize, Vector2.UnitX);
    }

    private static void AddGround(
        in Routes routes,
        in CollisionLevel level,
        int column,
        Vector2 ground)
    {
        var right = ground.X + (Tiles.Size / 2f);
        var left = right - Tiles.Size;
        for (var i = 1; i < routes.Surfaces.Count; i++)
        {
            ref var surface = ref routes.Surfaces[i];
            if (surface.Right != left)
            {
                continue;
            }

            var before = new Vector2(ground.X - Tiles.Size, routes.Heights[(i * routes.ColumnCount) + column - 1]);
            if (CanWalk(level, before, ground))
            {
                surface.Right = right;
                routes.Heights[(i * routes.ColumnCount) + column] = ground.Y;
                return;
            }
        }

        var added = new Surface
        {
            Left = left,
            Right = right
        };
        if (routes.Surfaces.Count == MostSurfaces)
        {
            return;
        }

        _ = routes.Surfaces.Add(added);
        routes.Heights[((routes.Surfaces.Count - 1) * routes.ColumnCount) + column] = ground.Y;
    }

    private static bool CanWalk(
        in CollisionLevel level,
        Vector2 from,
        Vector2 to)
    {
        var isSteep = MathF.Abs(to.Y - from.Y) > Tiles.Size;
        return !isSteep && !level.TryHitSegment(from + new Vector2(0, LiftToWalk), to - from, out _);
    }

    private static void AddLinks(in Routes routes, in CollisionLevel level)
    {
        for (var upper = 1; upper < routes.Surfaces.Count; upper++)
        {
            for (var lower = 1; lower < routes.Surfaces.Count; lower++)
            {
                if (upper != lower)
                {
                    AddLinksAtEnd(
                        routes,
                        level,
                        upper,
                        lower,
                        side: -1);
                    AddLinksAtEnd(
                        routes,
                        level,
                        upper,
                        lower,
                        side: 1);
                }
            }
        }
    }

    private static void AddLinksAtEnd(
        in Routes routes,
        in CollisionLevel level,
        int upper,
        int lower,
        int side)
    {
        ref readonly var upperSurface = ref routes.Surfaces[upper];
        ref readonly var lowerSurface = ref routes.Surfaces[lower];
        var ledge = side > 0 ? upperSurface.Right : upperSurface.Left;
        var besideLedge = ledge + (side * UnitsBesideALedge);
        var lowerX = Math.Clamp(besideLedge, lowerSurface.Left, lowerSurface.Right);
        if ((lowerX - besideLedge) * side < 0)
        {
            return;
        }

        var upperHeight = GetHeight(routes, upper, ledge - side);
        var lowerHeight = GetHeight(routes, lower, lowerX);
        var rise = upperHeight - lowerHeight;
        var isClear = rise >= 0 && IsClear(
            level,
            new Vector2(lowerX, lowerHeight),
            new Vector2(ledge, upperHeight));
        if (!isClear)
        {
            return;
        }

        var isBeside = lowerX == besideLedge;
        var gap = MathF.Abs(lowerX - ledge) - CharacterFunctions.HalfSize.X;
        var up = new SurfaceLink
        {
            From = lower,
            To = upper,
            TakeoffX = lowerX,
            BesideLandingX = besideLedge,
            LandingX = ledge - (side * UnitsOntoASurface),
            LandingHeight = upperHeight,
            Rise = rise,
            Gap = gap,
            IsJump = true
        };
        var lowerLandingX = isBeside ? lowerX : lowerX + (side * UnitsOntoASurface);
        var down = new SurfaceLink
        {
            From = upper,
            To = lower,
            TakeoffX = isBeside ? lowerX : ledge,
            BesideLandingX = lowerLandingX,
            LandingX = lowerLandingX,
            LandingHeight = lowerHeight,
            Rise = -rise,
            Gap = gap,
            IsJump = !isBeside
        };
        if (routes.Links.Count <= MostLinks - 2)
        {
            _ = routes.Links.Add(up);
            _ = routes.Links.Add(down);
        }
    }

    private static bool IsClear(
        in CollisionLevel level,
        Vector2 lower,
        Vector2 ledge)
    {
        var groundToCenter = new Vector2(0, CharacterFunctions.HalfSize.Y + LiftToStand);
        var start = lower + groundToCenter;
        var overLower = new Vector2(lower.X, ledge.Y) + groundToCenter;
        var end = ledge + groundToCenter;
        return !level.OverlapsBox(start, HalfSizeToFit, Vector2.UnitX)
            && !level.OverlapsBox(end, HalfSizeToFit, Vector2.UnitX)
            && !level.TryHitBox(start, HalfSizeToFit, overLower - start, out _)
            && !level.TryHitBox(overLower, HalfSizeToFit, end - overLower, out _);
    }
}
