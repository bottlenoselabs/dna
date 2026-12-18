// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

internal struct OneFrameGame : IGame
{
    public const int Width = 640;
    public const int Height = 360;

    public static byte[] Pixels { get; } = new byte[Width * Height * 4];

    public static bool IsTemperatureShown { get; set; }

    public static bool AreCloudsShown { get; set; }

    public static bool IsWindShown { get; set; }

    public static bool AreGrazersShown { get; set; }

    public static int DaysBeforeTheFrame { get; set; } = 3;

    public static float CloudDriftDays { get; set; }

    public static int Run()
    {
        var planet = Planet.Create(1);
        var pictureResult = Picture.Create(planet);
        if (pictureResult.IsError)
        {
            Log.Error("The planet couldn't be drawn: {0}"u8, pictureResult.Error);
            planet.Destroy();
            return 1;
        }

        var picture = pictureResult.Value;
        var camera = new Camera();
        var clock = Time.CreateClock();
        clock.Speed = 240;
        var daylight = new Daylight();
        var numbers = Numbers.Create();
        var history = History.Create();
        var view = new View
        {
            IsTemperatureShown = IsTemperatureShown,
            AreCloudsShown = AreCloudsShown,
            IsWindShown = IsWindShown,
            AreGrazersShown = AreGrazersShown
        };
        var cloudDrift = new CloudDrift(CloudDriftDays);
        history.Record(planet);
        for (var step = 0; step < DaysBeforeTheFrame * Climate.StepsPerDay; step++)
        {
            planet.Step();
            history.Record(planet);
        }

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
            var screenWidth = Numbers.BeginUi(renderTarget);
            numbers.Show(
                history,
                screenWidth,
                ref view);
            screenWidth = Numbers.BeginUi(renderTarget);
            numbers.Show(
                history,
                screenWidth,
                ref view);
            picture.Draw(
                frame.Commands,
                renderTarget,
                camera,
                planet,
                daylight,
                cloudDrift,
                view);
            frame.End();
            GpuDevice.WaitIdle();
            renderTarget.ReadPixels(Pixels);
        }

        history.Destroy();
        numbers.Destroy();
        planet.Destroy();
        return 0;
    }
}
