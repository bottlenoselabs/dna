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
        var pictureResult = PlanetPicture.Create(planet);
        if (pictureResult.IsError)
        {
            Log.Error("The planet couldn't be drawn: {0}"u8, pictureResult.Error);
            planet.Destroy();
            return 1;
        }

        var picture = pictureResult.Value;
        var camera = new PlanetCamera();
        var clock = PlanetTime.CreateClock();
        clock.Speed = 240;
        var daylight = new PlanetDaylight();
        var numbers = PlanetNumbers.Create();
        daylight.Update(
            planet,
            clock,
            TimeSpan.FromSeconds(1));
        numbers.Write(
            planet,
            clock,
            camera.LookingAt);
        if (Game.BeginFrame(out var frame) && frame.TryGetRenderTarget(out var renderTarget))
        {
            PlanetNumbers.BeginUi(renderTarget);
            numbers.Show();
            PlanetNumbers.BeginUi(renderTarget);
            numbers.Show();
            picture.Draw(
                frame.Commands,
                renderTarget,
                camera,
                planet,
                daylight);
            frame.End();
            GpuDevice.WaitIdle();
            renderTarget.ReadPixels(Pixels);
        }

        numbers.Destroy();
        planet.Destroy();
        return 0;
    }
}
