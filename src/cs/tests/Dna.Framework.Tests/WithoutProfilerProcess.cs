// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class WithoutProfilerProcess
{
    public const string Variable = "DNA_TESTS_GAME_WITHOUT_PROFILER";

    [ModuleInitializer]
    internal static void PlayIfAsked()
    {
        if (Environment.GetEnvironmentVariable(Variable) == null)
        {
            return;
        }

        AppContext.SetSwitch(Profiler.IsEnabledSwitch, false);
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Automation = new AppAutomationOptions { FrameCount = 1 }
        };
        Environment.Exit(App.Run<WithoutGpuGame>(appOptions));
    }
}
