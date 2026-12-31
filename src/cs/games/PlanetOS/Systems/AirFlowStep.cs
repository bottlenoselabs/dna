// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct AirFlowStep : IParallelSystem
{
    public static float BudgetShare => 0.01f;

    public static int ProgressesPerRun => Climate.StepsPerDay;

    public void Run(in EntityBatch batch)
    {
        var neighbors = batch.Read<Neighbors>();
        var motions = batch.Read<AirMotion>();
        var flows = batch.Write<AirFlow>();
        foreach (var cell in batch)
        {
            var cellNeighbors = neighbors[cell];
            var flowOut = motions[cell].FlowsOut;
            flows.Get(cell) = new AirFlow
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
