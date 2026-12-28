// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct PlanetOSGame : IGame
{
    private const uint Seed = 1;

    private static ReadOnlySpan<byte> EditorName => "bottlenoselabs.Dna.Editor"u8;

    public static int Run()
    {
        var editor = default(Plugin);
        if (Plugin.IsIncluded(EditorName))
        {
            var editorResult = Plugin.Load(EditorName);
            if (editorResult.IsError)
            {
                Log.Error("The in-game editor couldn't start: {0}"u8, editorResult.Error);
                return 1;
            }

            editor = editorResult.Value;
        }

        var planet = Planet.Create(Seed);
        var world = planet.World;
        var imageResult = Image.Create(world);
        if (imageResult.IsError)
        {
            Log.Error("The planet couldn't be drawn: {0}"u8, imageResult.Error);
            planet.Destroy();
            editor.Destroy();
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
        var history = History.Create();
        history.Record(world);
        var view = View.CreateDefault();
        var gameArea = new GpuViewport { Size = Vector2.One };

        while (Game.BeginFrame(out var frame))
        {
            while (Input.PollEvent(out var inputEvent))
            {
                var isForUi = editor.HandleEvent(inputEvent) || Ui.HandleEvent(inputEvent);
                if (isForUi || editor.HasInput || menus.IsShown)
                {
                    continue;
                }

                if (inputEvent.Type == InputEventType.KeyDown && inputEvent.Key == Key.Escape)
                {
                    menus.Pause();
                    camera.LetGo();
                    continue;
                }

                view.Handle(inputEvent);
                Time.Handle(ref clock, inputEvent);
                camera.Handle(
                    inputEvent,
                    gameArea.Size.Y,
                    sky.Spin);
            }

            if (editor.HasInput)
            {
                camera.LetGo();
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
                history.Record(world);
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
            var cells = world.Get<Cells>().Table;
            ref readonly var grazers = ref world.Get<GrazerTotals>();
            ReadOnlySpan<Ice> ice = cells.GetSpan<Ice>();
            ReadOnlySpan<PlantCover> plantCover = cells.GetSpan<PlantCover>();
            ReadOnlySpan<PlantCarbon> plantCarbon = cells.GetSpan<PlantCarbon>();
            ReadOnlySpan<CloudCover> cloudCover = cells.GetSpan<CloudCover>();
            frame.AddToStateHash(clock.StepCount);
            frame.AddToStateHash(ice);
            frame.AddToStateHash(plantCover);
            frame.AddToStateHash(plantCarbon);
            frame.AddToStateHash(cloudCover);
            frame.AddToStateHash(grazers.Count);
            frame.AddToStateHash(grazers.HerdCount);
            frame.AddToStateHash(world.Get<HunterTotals>().Count);
            frame.AddToStateHash(grazers.Carbon);
            frame.AddToStateHash(lookingAt);
            frame.AddToStateHash(world.Get<SolarSystem>().Seed);
            Profiler.End();

            numbers.Write(
                world,
                clock,
                lookingAt);

            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                Profiler.Begin("Ui"u8, budgetShare: 0.06f);
                var screenWidth = Numbers.BeginUi(renderTarget, frame.ElapsedTime);
                if (!menus.IsShown)
                {
                    numbers.Show(
                        history,
                        screenWidth,
                        ref view);
                }

                gameArea = editor.Show(ref clock);
                if (IsNewSolarSystemWanted(editor, world))
                {
                    SolarSystemFunctions.Replace(world);
                    sky.Update(
                        world,
                        daylight,
                        clock.StepFraction);
                }

                if (!menus.IsShown && !editor.HasInput)
                {
                    Numbers.ShowPauseKey(gameArea, renderTarget.Width / screenWidth);
                }

                menus.Show(ref view, ref clock);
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
                    view);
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
            ref history,
            ref editor);
        return 0;
    }

    private static bool IsNewSolarSystemWanted(Plugin editor, World world)
    {
        if (!editor.BeginWindow("Solar system"u8))
        {
            return false;
        }

        var orbits = world.Query<Orbit>();
        Ui.Text("{0} planets"u8, orbits.Without<ChildOf>().Count);
        Ui.Text("{0} moons"u8, orbits.With<ChildOf>().Count);
        var isWanted = Ui.Button("New solar system"u8);
        Ui.Tooltip("Makes another sun, planets and moons around the same living planet"u8);
        editor.EndWindow();
        return isWanted;
    }

    private static void Destroy(
        ref Planet planet,
        ref Numbers numbers,
        ref History history,
        ref Plugin editor)
    {
        history.Destroy();
        numbers.Destroy();
        planet.Destroy();
        editor.Destroy();
    }
}
