// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct AirFlowStep : IJobBatch
{
    public ArrayFixed<Neighbors> Neighbors { get; init; }

    public ArrayFixed<Vector4> FlowsOut { get; init; }

    public ArrayFixed<AirFlow> Flows { get; init; }

    public void Execute(
        int start,
        int end)
    {
        ReadOnlySpan<Neighbors> neighbors = Neighbors.AsSpan();
        ReadOnlySpan<Vector4> flowsOut = FlowsOut.AsSpan();
        var flows = Flows.AsSpan();
        for (var cell = start; cell < end; cell++)
        {
            var cellNeighbors = neighbors[cell];
            var flowOut = flowsOut[cell];
            flows[cell] = new AirFlow
            {
                InFromLeft = GetFlowFrom(flowsOut, neighbors, cellNeighbors.Left, cell),
                InFromRight = GetFlowFrom(flowsOut, neighbors, cellNeighbors.Right, cell),
                InFromBelow = GetFlowFrom(flowsOut, neighbors, cellNeighbors.Below, cell),
                InFromAbove = GetFlowFrom(flowsOut, neighbors, cellNeighbors.Above, cell),
                Out = flowOut.X + flowOut.Y + flowOut.Z + flowOut.W
            };
        }
    }

    private static float GetFlowFrom(
        ReadOnlySpan<Vector4> flowsOut,
        ReadOnlySpan<Neighbors> neighbors,
        int neighbor,
        int cell)
    {
        var neighborsOfNeighbor = neighbors[neighbor];
        var flowsOfNeighbor = flowsOut[neighbor];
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
