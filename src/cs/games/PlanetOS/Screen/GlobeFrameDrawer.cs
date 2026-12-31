// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct GlobeFrameDrawer
{
    private const int VerticesPerTile = 30;
    private const int VerticesPerCloud = 6;
    private const int VerticesPerArrow = 9;
    private const int VerticesPerGrazer = 6;
    private const int CellsBetweenArrows = 4;
    private const int ArrowCount = Grid.CellCount / (CellsBetweenArrows * CellsBetweenArrows);

    public GpuRenderPipeline TilesPipeline { get; init; }

    public GpuRenderPipeline GrazersPipeline { get; init; }

    public GpuRenderPipeline CloudsPipeline { get; init; }

    public GpuRenderPipeline WindPipeline { get; init; }

    public ulong Arguments { get; init; }

    public int GrazerCount { get; init; }

    public bool AreCloudsDrawn { get; init; }

    public bool IsWindDrawn { get; init; }

    public void Draw(GpuCommands commands)
    {
        if (Arguments == 0)
        {
            return;
        }

        commands.BindPipeline(TilesPipeline);
        commands.Draw(Arguments, Grid.CellCount * VerticesPerTile);
        if (GrazerCount > 0)
        {
            commands.BindPipeline(GrazersPipeline);
            commands.Draw(Arguments, GrazerCount * VerticesPerGrazer);
        }

        if (AreCloudsDrawn)
        {
            commands.BindPipeline(CloudsPipeline);
            commands.Draw(Arguments, Grid.CellCount * VerticesPerCloud);
        }

        if (IsWindDrawn)
        {
            commands.BindPipeline(WindPipeline);
            commands.Draw(Arguments, ArrowCount * VerticesPerArrow);
        }
    }
}
