// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal readonly struct PlanetAirFlowStep : IJobBatch
{
    public ArrayFixed<PlanetNeighbors> Neighbors { get; init; }

    public ArrayFixed<Vector4> FlowsOut { get; init; }

    public ArrayFixed<PlanetAirFlow> Flows { get; init; }

    public void Execute(
        int start,
        int end)
    {
        ReadOnlySpan<PlanetNeighbors> neighbors = Neighbors.AsSpan();
        ReadOnlySpan<Vector4> flowsOut = FlowsOut.AsSpan();
        var flows = Flows.AsSpan();
        for (var cell = start; cell < end; cell++)
        {
            var cellNeighbors = neighbors[cell];
            var flowOut = flowsOut[cell];
            flows[cell] = new PlanetAirFlow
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
        ReadOnlySpan<PlanetNeighbors> neighbors,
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
