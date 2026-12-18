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
        var numbers = PlanetNumbers.Create();
        var history = PlanetHistory.Create();
        history.Record(planet);
        var isTemperatureShown = false;
        var areCloudsShown = true;
        var screenHeight = 1;

        while (Game.BeginFrame(out var frame))
        {
            while (Input.PollEvent(out var inputEvent))
            {
                if (inputEvent.Type == InputEventType.KeyDown && inputEvent.Key == Key.Escape)
                {
                    Destroy(
                        ref planet,
                        ref numbers,
                        ref history);
                    return 0;
                }

                if (Ui.HandleEvent(inputEvent))
                {
                    continue;
                }

                if (inputEvent.Type == InputEventType.KeyDown && inputEvent.Key == Key.T)
                {
                    isTemperatureShown = !isTemperatureShown;
                }

                if (inputEvent.Type == InputEventType.KeyDown && inputEvent.Key == Key.C)
                {
                    areCloudsShown = !areCloudsShown;
                }

                PlanetTime.Handle(ref clock, inputEvent);
                camera.Handle(inputEvent, screenHeight);
            }

            clock.Advance(frame.ElapsedTime);
            var stepCount = 0;
            while (clock.TryStep())
            {
                stepCount++;
            }

            while (stepCount > 0)
            {
                stepCount -= planet.Step(stepCount);
                history.Record(planet);
            }

            daylight.Update(
                planet,
                clock,
                frame.ElapsedTime);

            frame.AddToStateHash(clock.StepCount);
            frame.AddToStateHash(planet.Ice);
            frame.AddToStateHash(planet.Plants);
            frame.AddToStateHash(planet.CarbonOfCells);
            frame.AddToStateHash(planet.Clouds);
            frame.AddToStateHash(camera.LookingAt);

            numbers.Write(
                planet,
                clock,
                camera.LookingAt);

            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                screenHeight = renderTarget.Height;
                var screenWidth = PlanetNumbers.BeginUi(renderTarget);
                numbers.Show(
                    history,
                    screenWidth,
                    ref isTemperatureShown,
                    ref areCloudsShown);
                picture.Draw(
                    frame.Commands,
                    renderTarget,
                    camera,
                    planet,
                    daylight,
                    isTemperatureShown,
                    areCloudsShown);
            }

            frame.End();
        }

        Destroy(
            ref planet,
            ref numbers,
            ref history);
        return 0;
    }

    private static void Destroy(
        ref Planet planet,
        ref PlanetNumbers numbers,
        ref PlanetHistory history)
    {
        history.Destroy();
        numbers.Destroy();
        planet.Destroy();
    }
}
