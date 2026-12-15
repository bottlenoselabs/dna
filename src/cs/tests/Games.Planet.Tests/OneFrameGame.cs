// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

internal struct OneFrameGame : IGame
{
    public const int Width = 640;
    public const int Height = 360;

    public static byte[] Pixels { get; } = new byte[Width * Height * 4];

    public static int Run()
    {
        var planet = Planet.Create(1);
        var picture = PlanetPicture.Create(planet);
        var camera = new PlanetCamera();
        if (Game.BeginFrame(out var frame) && frame.TryGetRenderTarget(out var renderTarget))
        {
            picture.Draw(
                frame.Commands,
                renderTarget,
                camera,
                planet);
            frame.End();
            Gpu.WaitIdle();
            renderTarget.ReadPixels(Pixels);
        }

        return 0;
    }
}
