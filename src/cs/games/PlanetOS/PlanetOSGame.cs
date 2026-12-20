// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct PlanetOSGame : IGame
{
    private const uint Seed = 1;

    public static int Run()
    {
        var editorResult = Plugin.Load<EditorPlugin>();
        if (editorResult.IsError)
        {
            Log.Error("The in-game editor couldn't start: {0}"u8, editorResult.Error);
            return 1;
        }

        var editor = editorResult.Value;
        var planet = Planet.Create(Seed);
        var world = planet.World;
        var pictureResult = Picture.Create(world);
        if (pictureResult.IsError)
        {
            Log.Error("The planet couldn't be drawn: {0}"u8, pictureResult.Error);
            planet.Destroy();
            editor.Destroy();
            return 1;
        }

        var picture = pictureResult.Value;
        var camera = new Camera();
        var clock = Time.CreateClock();
        var daylight = new Daylight();
        var cloudDrift = new CloudDrift();
        var numbers = Numbers.Create();
        var history = History.Create();
        history.Record(world);
        var view = View.CreateDefault();
        var screenHeight = 1;

        while (Game.BeginFrame(out var frame))
        {
            while (Input.PollEvent(out var inputEvent))
            {
                if (editor.HandleEvent(inputEvent) || Ui.HandleEvent(inputEvent))
                {
                    continue;
                }

                if (inputEvent.Type == InputEventType.KeyDown && inputEvent.Key == Key.Escape)
                {
                    Destroy(
                        ref planet,
                        ref numbers,
                        ref history,
                        ref editor);
                    return 0;
                }

                view.Handle(inputEvent);
                Time.Handle(ref clock, inputEvent);
                camera.Handle(inputEvent, screenHeight);
            }

            clock.Advance(frame.ElapsedTime);
            var stepCount = 0;
            while (clock.TryStep())
            {
                stepCount++;
            }

            Profiler.Begin("Steps"u8);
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

            Profiler.Begin("State hash"u8, TimeSpan.FromMilliseconds(1));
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
            frame.AddToStateHash(camera.LookingAt);
            Profiler.End();

            numbers.Write(
                world,
                clock,
                camera.LookingAt);

            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                screenHeight = renderTarget.Height;
                Profiler.Begin("Ui"u8, TimeSpan.FromMilliseconds(1));
                var screenWidth = Numbers.BeginUi(renderTarget, frame.ElapsedTime);
                Numbers.ShowVersion();
                numbers.Show(
                    history,
                    screenWidth,
                    ref view);
                Numbers.ShowEditor(editor, ref clock);
                Profiler.End();
                Profiler.Begin("Picture"u8, TimeSpan.FromMilliseconds(1));
                picture.Draw(
                    frame.Commands,
                    renderTarget,
                    camera,
                    world,
                    daylight,
                    cloudDrift,
                    view);
                Profiler.End();
            }

            frame.End();
        }

        Destroy(
            ref planet,
            ref numbers,
            ref history,
            ref editor);
        return 0;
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
