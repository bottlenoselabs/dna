// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class WaitingText
{
    public static void Show(in GameRun run, StringSpan waiting)
    {
        StudioUi.Text(run.Connection.IsPluginMissing ? "The game runs without DNA Studio's plugin."u8 : waiting);
    }
}
