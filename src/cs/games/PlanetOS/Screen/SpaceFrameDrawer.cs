// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct SpaceFrameDrawer
{
    private const int VerticesPerBody = 6 * 24 * 24 * 6;

    public GpuRenderPipeline BodiesPipeline { get; init; }

    public ulong Arguments { get; init; }

    public int BodyCount { get; init; }

    public ShapeFrameDrawer OrbitsDrawer { get; init; }

    public void Draw(GpuCommands commands)
    {
        if (Arguments != 0)
        {
            commands.BindPipeline(BodiesPipeline);
            commands.Draw(Arguments, VerticesPerBody, BodyCount);
        }

        OrbitsDrawer.Draw(commands);
    }
}
