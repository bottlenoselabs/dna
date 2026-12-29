// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct StudioGame : IApp
{
    public const string Variable = "DNA_TESTS_STUDIO";
    public const int ExitCode = 7;
    private const int LastStep = 3;

    [ModuleInitializer]
    internal static void RunIfAsked()
    {
        if (Environment.GetEnvironmentVariable(Variable) == null)
        {
            return;
        }

        var options = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16
        };
        Environment.Exit(App.Run<StudioGame>(options));
    }

    public static int Run()
    {
        var clock = new GameClock(60) { IsPaused = true };
        while (clock.StepCount < LastStep && App.BeginFrame(out var frame))
        {
            StudioConnection.Update(ref clock);
            clock.Advance(frame.ElapsedTime);
            while (clock.TryStep())
            {
            }

            frame.End();
        }

        return ExitCode;
    }
}
