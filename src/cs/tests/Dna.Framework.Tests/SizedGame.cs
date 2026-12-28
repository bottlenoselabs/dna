// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct SizedGame : IGame
{
    public static List<(int Width, int Height)> Sizes { get; } = [];

    public static int Run()
    {
        Sizes.Clear();
        while (Game.BeginFrame(out var frame))
        {
            var size = frame.TryGetRenderTarget(out var renderTarget) ? (renderTarget.Width, renderTarget.Height) : (0, 0);
            Sizes.Add(size);
            frame.End();
        }

        return 0;
    }
}
