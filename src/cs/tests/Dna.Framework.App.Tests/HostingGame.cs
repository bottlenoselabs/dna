// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct HostingGame : IApp
{
    public static bool IsMultiplayer { get; private set; }

    public static int Run()
    {
        var options = new MultiplayerOptions
        {
            Version = "1.0"u8,
            PlayerCount = 2,
            InputBytes = 1,
            StepsPerSecond = 60
        };
        MultiplayerSession session = default;
        while (App.BeginFrame(out var frame))
        {
            if (!session.IsAlive)
            {
                session = MultiplayerSession.CreateHost(options, 0).Value;
                IsMultiplayer = App.IsMultiplayer;
            }

            frame.End();
        }

        session.Destroy();
        return 0;
    }
}
