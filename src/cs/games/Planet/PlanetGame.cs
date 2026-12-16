// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct PlanetGame : IGame
{
    private const uint Seed = 1;

    public static int Run()
    {
        var planet = Planet.Create(Seed);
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
        var daylight = new PlanetDaylight();
        var text = PlanetText.Create();
        var numbers = PlanetNumbers.Create();
        var screenHeight = 1;

        while (Game.BeginFrame(out var frame))
        {
            while (Input.PollEvent(out var inputEvent))
            {
                if (inputEvent.Type == InputEventType.KeyDown && inputEvent.Key == Key.Escape)
                {
                    Destroy(
                        ref planet,
                        ref text,
                        ref numbers);
                    return 0;
                }

                PlanetTime.Handle(ref clock, inputEvent);
                camera.Handle(inputEvent, screenHeight);
            }

            clock.Advance(frame.ElapsedTime);
            while (clock.TryStep())
            {
                planet.Step();
            }

            daylight.Update(
                planet,
                clock,
                frame.ElapsedTime);

            frame.AddToStateHash(clock.StepCount);
            frame.AddToStateHash(planet.Ice);
            frame.AddToStateHash(camera.LookingAt);

            text.Clear();
            numbers.Write(
                text,
                planet,
                clock,
                camera.LookingAt);

            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                screenHeight = renderTarget.Height;
                picture.Draw(
                    frame.Commands,
                    renderTarget,
                    camera,
                    planet,
                    daylight,
                    text);
            }

            frame.End();
        }

        Destroy(
            ref planet,
            ref text,
            ref numbers);
        return 0;
    }

    private static void Destroy(
        ref Planet planet,
        ref PlanetText text,
        ref PlanetNumbers numbers)
    {
        numbers.Destroy();
        text.Destroy();
        planet.Destroy();
    }
}
