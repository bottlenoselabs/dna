// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct PlanetOSGame : IApp
{
    private const uint Seed = 1;

    public static int Run()
    {
        var loaded = PluginList.Load();
        if (!loaded.TryGetValue(out var plugins))
        {
            Log.Error("A plugin couldn't start: {0}"u8, loaded.Error);
            return 1;
        }

        var planet = Planet.Create(Seed);
        var world = planet.World;
        var imageResult = Image.Create(world);
        if (imageResult.IsError)
        {
            Log.Error("The planet couldn't be drawn: {0}"u8, imageResult.Error);
            planet.Destroy();
            plugins.Destroy();
            return 1;
        }

        var image = imageResult.Value;
        var sky = new Sky();
        var camera = new Camera();
        var clock = Time.CreateClock();
        var daylight = new Daylight();
        var cloudDrift = new CloudDrift();
        var menus = Menus.Create();
        GameUi.ReadSettings();
        var numbers = Numbers.Create();
        world.Set(default(History));
        world.Set(View.CreateDefault());
        world.Get<History>().Record(world);
        var gameArea = new GpuViewport { Size = Vector2.One };

        while (App.BeginFrame(out var frame))
        {
            while (Input.PollEvent(out var inputEvent))
            {
                var isForUi = plugins.HandleEvent(inputEvent) || Ui.HandleEvent(inputEvent);
                if (isForUi || plugins.HasInput || menus.IsShown)
                {
                    continue;
                }

                if (inputEvent.Type == InputEventType.KeyDown && inputEvent.Key == Key.Escape)
                {
                    menus.Pause();
                    camera.LetGo();
                    continue;
                }

                world.Get<View>().Handle(inputEvent);
                Time.Handle(ref clock, inputEvent);
                camera.Handle(
                    inputEvent,
                    gameArea.Size.Y,
                    sky.Spin);
            }

            if (plugins.HasInput)
            {
                camera.LetGo();
            }

            StudioConnection.Update(ref clock);
            plugins.Update(ref clock);
            if (!menus.IsShown)
            {
                clock.Advance(frame.ElapsedTime);
            }

            var stepCount = 0;
            while (clock.TryStep())
            {
                stepCount++;
            }

            Profiler.Begin("Steps"u8, budgetShare: 0.72f);
            while (stepCount > 0)
            {
                stepCount -= planet.Step(stepCount);
                world.Get<History>().Record(world);
            }

            Profiler.End();

            daylight.Update(
                world,
                clock,
                frame.ElapsedTime);
            cloudDrift.Update(clock, frame.ElapsedTime);
            sky.Update(
                world,
                daylight,
                clock.StepFraction);
            var lookingAt = camera.GetLookingAt(sky.Spin);

            Profiler.Begin("State hash"u8, budgetShare: 0.06f);
            frame.AddToStateHash(clock.StepCount);
            frame.AddToStateHash(world);
            frame.AddToStateHash(lookingAt);
            Profiler.End();

            numbers.Write(
                world,
                clock,
                lookingAt);

            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                Profiler.Begin("Ui"u8, budgetShare: 0.06f);
                var screenWidth = Numbers.BeginUi(renderTarget, frame.ElapsedTime);
                gameArea = plugins.Show(ref clock);
                sky.Update(
                    world,
                    daylight,
                    clock.StepFraction);
                if (!menus.IsShown)
                {
                    numbers.Show(gameArea, renderTarget.Width / screenWidth);
                }

                if (!menus.IsShown && !plugins.HasInput)
                {
                    Numbers.ShowPauseKey(gameArea, renderTarget.Width / screenWidth);
                }

                menus.Show(ref world.Get<View>(), ref clock);
                Profiler.End();
                Profiler.Begin("Image"u8, budgetShare: 0.06f);
                image.Draw(
                    frame.Commands,
                    renderTarget,
                    gameArea,
                    camera,
                    world,
                    sky,
                    daylight,
                    cloudDrift,
                    world.Get<View>());
                Profiler.End();
            }

            frame.End();
            if (menus.IsQuitChosen)
            {
                break;
            }
        }

        Destroy(
            ref planet,
            ref numbers,
            ref plugins);
        return 0;
    }

    private static void Destroy(
        ref Planet planet,
        ref Numbers numbers,
        ref PluginList plugins)
    {
        numbers.Destroy();
        planet.Destroy();
        plugins.Destroy();
    }
}
