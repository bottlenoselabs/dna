// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public partial struct ShapeBatch
{
    private const int HasFlatDashes = 1 << 10;
    private const int HasDashesWithEnds = 1 << 11;
    private const int StepsPerPeriod = 1 << 16;
    private const int OffsetShift = 48;
    private const int DashShareShift = 32;

    private static bool CanDraw(in ShapeDash dash)
    {
        if (dash.IsSolid || dash.Cap != ShapeCap.Square)
        {
            return true;
        }

        Checks.Fail("A ShapeDash takes round or flat ends: only a path has square ones."u8);
        return false;
    }

    private static void SetDash(
        Span<Shape> segments,
        in ShapeDash dash,
        float pathLength,
        bool isClosed)
    {
        var dashLength = Math.Max(dash.Length, 0);
        var period = dashLength + dash.GapLength;
        var dashSteps = Math.Min((int)MathF.Ceiling(dashLength / period * StepsPerPeriod), StepsPerPeriod - 1);
        var fittedPeriod = GetFittedPeriod(
            dash,
            period,
            (float)dashSteps / StepsPerPeriod,
            pathLength,
            isClosed);
        var offsetSteps = (int)MathF.Round((dash.Offset - MathF.Floor(dash.Offset)) * StepsPerPeriod) % StepsPerPeriod;
        var values = BitConverter.SingleToUInt32Bits(fittedPeriod) | ((ulong)dashSteps << DashShareShift) | ((ulong)offsetSteps << OffsetShift);
        var variant = (dash.Cap == ShapeCap.Flat ? HasFlatDashes : 0) | (isClosed ? 0 : HasDashesWithEnds);
        for (var index = 0; index < segments.Length; index++)
        {
            ref var segment = ref segments[index];
            segment.Image = values;
            segment.Variant |= variant;
            segment.Kind = ShapeKind.PathSegmentDashed;
        }
    }

    private static float GetFittedPeriod(
        in ShapeDash dash,
        float period,
        float dashShare,
        float pathLength,
        bool isClosed)
    {
        if (isClosed)
        {
            return pathLength / Math.Max(MathF.Round(pathLength / period), 1);
        }

        if (dash.Fit == ShapeDashFit.Exact)
        {
            return period;
        }

        var fewestDashes = dashShare > 0 ? 1 : 2;
        var dashCount = Math.Max(MathF.Round((pathLength / period) + 1 - dashShare), fewestDashes);
        return pathLength / (dashCount - 1 + dashShare);
    }
}
