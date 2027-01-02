// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct MemoryWarningGame : IApp
{
    public static int WarningCountWhileRunning { get; private set; }

    public static int Run()
    {
        WarningCountWhileRunning = 0;
        while (App.BeginFrame(out var frame))
        {
            WarningCountWhileRunning = LogMessages.Messages.Count(static message => message.Contains("'GPU' went over its", StringComparison.Ordinal));
            Memory.GpuBudget.SetMeasured(Memory.GpuBudget.Limit + 1);
            frame.End();
        }

        return 0;
    }
}
