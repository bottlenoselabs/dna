// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class RouteFunctions
{
    public static int FindFirstLink(
        in Routes routes,
        in Character character,
        float stepSeconds,
        int from,
        float fromX,
        int to,
        float toX)
    {
        Span<float> distances = stackalloc float[SurfaceFunctions.MostSurfaces];
        Span<float> arrivals = stackalloc float[SurfaceFunctions.MostSurfaces];
        Span<int> firstLinks = stackalloc int[SurfaceFunctions.MostSurfaces];
        distances.Fill(float.PositiveInfinity);
        firstLinks.Clear();
        distances[from] = 0;
        arrivals[from] = fromX;
        ReadOnlySpan<SurfaceLink> links = routes.Links.AsSpan();
        var isShorter = true;
        for (var round = 0; isShorter && round < routes.Surfaces.Count; round++)
        {
            isShorter = false;
            for (var i = 1; i < links.Length; i++)
            {
                ref readonly var link = ref links[i];
                if (float.IsInfinity(distances[link.From]) || !CanMake(link, character, stepSeconds))
                {
                    continue;
                }

                var distance = distances[link.From]
                    + MathF.Abs(link.TakeoffX - arrivals[link.From])
                    + MathF.Abs(link.LandingX - link.TakeoffX)
                    + MathF.Abs(link.Rise);
                if (link.To == to)
                {
                    distance += MathF.Abs(toX - link.LandingX);
                }

                if (distance < distances[link.To])
                {
                    distances[link.To] = distance;
                    arrivals[link.To] = link.LandingX;
                    firstLinks[link.To] = link.From == from ? i : firstLinks[link.From];
                    isShorter = true;
                }
            }
        }

        return firstLinks[to];
    }

    private static bool CanMake(
        in SurfaceLink link,
        in Character character,
        float stepSeconds)
    {
        if (!link.IsJump)
        {
            return true;
        }

        const float gravity = CharacterFunctions.GravityUnitsPerSecondSquared;
        var riseUnitsPerSecond = character.JumpUnitsPerSecond - (gravity * stepSeconds / 2);
        var squaredAtLanding = (riseUnitsPerSecond * riseUnitsPerSecond) - (2 * gravity * link.Rise);
        if (riseUnitsPerSecond <= 0 || squaredAtLanding <= 0)
        {
            return false;
        }

        var secondsInAir = (riseUnitsPerSecond + MathF.Sqrt(squaredAtLanding)) / gravity;
        return character.RunUnitsPerSecond * (secondsInAir - stepSeconds) >= link.Gap;
    }
}
