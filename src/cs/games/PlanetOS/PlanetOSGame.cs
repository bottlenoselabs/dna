// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct PlanetOSGame : IApp
{
    private const uint Seed = 1;

    public static int Run()
    {
        var planet = CreatePlanet(View.CreateDefault());
        var world = planet.World;
        var imageResult = Image.Create(world);
        if (imageResult.IsError)
        {
            Log.Error("The planet couldn't be drawn: {0}"u8, imageResult.Error);
            planet.Destroy();
            return 1;
        }

        var image = imageResult.Value;
        var sky = new Sky();
        var camera = new Camera();
        var pointer = new Pointer();
        var clock = Time.CreateClock();
        var daylight = new Daylight();
        var cloudDrift = new CloudDrift();
        var menus = Menus.Create();
        GameUi.ReadSettings();
        BlockKinds.Set();
        var isPlanetKept = PlanetSave.TryRead(world);
        clock.GoTo(world.Get<Climate>().StepCount);
        var gameArea = new GpuViewport { Size = Vector2.One };

        while (App.BeginFrame(out var frame))
        {
            foreach (ref readonly var inputEvent in frame.InputEvents)
            {
                var isForUi = Ui.HandleEvent(inputEvent);
                pointer.Handle(inputEvent, isForUi);
                if (isForUi || menus.IsShown)
                {
                    continue;
                }

                var isPausing = inputEvent.Type switch
                {
                    InputEventType.KeyDown => inputEvent.Key == Key.Escape,
                    InputEventType.GamepadButtonDown => inputEvent.GamepadButton == GamepadButton.Menu,
                    _ => false
                };
                if (isPausing)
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

            App.UpdateClock(ref clock);
            if (StudioSelection.TryTakeShow(out var shownEntity))
            {
                SelectedEntity.LookAt(shownEntity, ref camera);
            }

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

            var numbers = Numbers.Write(
                frame.MemoryCpu,
                world,
                clock,
                lookingAt);

            var drawPlanet = default(DrawPlanet);
            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                Profiler.Begin("Ui"u8, budgetShare: 0.06f);
                var screenWidth = Numbers.BeginUi(renderTarget, frame.ElapsedTime);
                gameArea = Ui.FreeArea;
                sky.Update(
                    world,
                    daylight,
                    clock.StepFraction);
                var planetImage = new PlanetImage(camera, sky, gameArea);
                SelectedEntity.Show(world, planetImage, gameArea);
                if (!menus.IsShown)
                {
                    if (!camera.IsDragging && pointer.TryGetPlace(gameArea, out var place))
                    {
                        var pixel = gameArea.Position + (place * gameArea.Size);
                        numbers.AddCell(world, daylight, planetImage.GetRay(pixel));
                    }

                    numbers.Show(gameArea, renderTarget.Width / screenWidth);
                    Numbers.ShowPauseKey(gameArea, renderTarget.Width / screenWidth);
                }

                menus.Show(ref world.Get<View>(), ref clock, isPlanetKept);
                DevUi.Show(gameArea);
                Profiler.End();
                Profiler.Begin("Image"u8, budgetShare: 0.06f);
                drawPlanet = image.CreateDrawJob(
                    world,
                    renderTarget,
                    gameArea,
                    camera,
                    sky,
                    daylight,
                    cloudDrift,
                    world.Get<View>(),
                    frame);
                Profiler.End();
            }

            Display.IsMouseHidden = camera.IsDragging;
            frame.Draw(drawPlanet);
            if (menus.IsQuitChosen)
            {
                break;
            }

            if (menus.TryTakeStartOver())
            {
                var view = world.Get<View>();
                planet.Destroy();
                planet = CreatePlanet(view);
                world = planet.World;
                clock.GoTo(0);
                daylight = new Daylight();
                cloudDrift = new CloudDrift();
            }
        }

        if (isPlanetKept)
        {
            PlanetSave.Write(world);
        }

        Gpu.WaitIdle();
        image.Destroy();
        planet.Destroy();
        return 0;
    }

    private static Planet CreatePlanet(in View view)
    {
        var planet = Planet.Create(Seed);
        var world = planet.World;
        world.Set(default(History));
        world.Set(view);
        world.Get<History>().Record(world);
        return planet;
    }
}
