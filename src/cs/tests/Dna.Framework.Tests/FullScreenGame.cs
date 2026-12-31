// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct FullScreenGame : IApp
{
    public static int KeptBeforeTheFrameEnds { get; private set; }

    public static int KeptAfterTheFrame { get; private set; }

    public static int Run()
    {
        FullScreenSetting.Read();
        while (App.BeginFrame(out var frame))
        {
            Display.IsFullScreen = true;
            KeptBeforeTheFrameEnds = KeptNumbers.Read("full-screen.txt"u8, 90);
            frame.End();
        }

        KeptAfterTheFrame = KeptNumbers.Read("full-screen.txt"u8, 90);
        PlayerDataFolder.Delete();
        return 0;
    }
}
