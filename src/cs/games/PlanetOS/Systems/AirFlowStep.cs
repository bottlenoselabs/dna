// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct AirFlowStep : IParallelSystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(0.2);

    public static int ProgressesPerRun => Climate.StepsPerDay;

    public void Run(
        in EntityTable table,
        int start,
        int end)
    {
        ReadOnlySpan<Neighbors> neighbors = table.GetSpan<Neighbors>();
        ReadOnlySpan<AirMotion> motions = table.GetSpan<AirMotion>();
        var flows = table.GetSpan<AirFlow>();
        for (var cell = start; cell < end; cell++)
        {
            var cellNeighbors = neighbors[cell];
            var flowOut = motions[cell].FlowsOut;
            flows[cell] = new AirFlow
            {
                InFromLeft = GetFlowFrom(motions, neighbors, cellNeighbors.Left, cell),
                InFromRight = GetFlowFrom(motions, neighbors, cellNeighbors.Right, cell),
                InFromBelow = GetFlowFrom(motions, neighbors, cellNeighbors.Below, cell),
                InFromAbove = GetFlowFrom(motions, neighbors, cellNeighbors.Above, cell),
                Out = flowOut.X + flowOut.Y + flowOut.Z + flowOut.W
            };
        }
    }

    private static float GetFlowFrom(
        ReadOnlySpan<AirMotion> motions,
        ReadOnlySpan<Neighbors> neighbors,
        int neighbor,
        int cell)
    {
        var neighborsOfNeighbor = neighbors[neighbor];
        var flowsOfNeighbor = motions[neighbor].FlowsOut;
        if (neighborsOfNeighbor.Left == cell)
        {
            return flowsOfNeighbor.X;
        }

        if (neighborsOfNeighbor.Right == cell)
        {
            return flowsOfNeighbor.Y;
        }

        if (neighborsOfNeighbor.Below == cell)
        {
            return flowsOfNeighbor.Z;
        }

        return neighborsOfNeighbor.Above == cell ? flowsOfNeighbor.W : 0;
    }
}
