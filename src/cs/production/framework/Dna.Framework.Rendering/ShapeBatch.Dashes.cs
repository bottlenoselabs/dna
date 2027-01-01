// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public partial struct ShapeBatch
{
    private const int HasFlatDashes = 1 << 10;
    private const int HasDashesWithEnds = 1 << 11;
    private const int HasDashes = 1 << 12;
    private const int HasDashesOnBorder = 1 << 13;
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
        var values = GetDashValues(
            dash,
            pathLength,
            0,
            isClosed,
            isReversed: false);
        var variant = GetDashVariant(dash, isClosed);
        for (var index = 0; index < segments.Length; index++)
        {
            ref var segment = ref segments[index];
            segment.Image = values;
            segment.Variant |= variant;
            segment.Kind = ShapeKind.PathSegmentDashed;
        }
    }

    private static void SetArcDash(
        ref Shape shape,
        in ShapeDash dash,
        float length,
        bool isClosed,
        bool isReversed)
    {
        if (dash.IsSolid || !(length > 0))
        {
            return;
        }

        shape.Image = GetDashValues(
            dash,
            length,
            0,
            isClosed,
            isReversed);
        shape.Variant |= HasDashes | GetDashVariant(dash, isClosed);
    }

    private static void SetBorderDash(
        ref Shape shape,
        in ShapeOptions options,
        float length,
        float startLength = 0,
        bool isReversed = false)
    {
        if (options.Dash.IsSolid || !(options.BorderWidth > 0) || !(length > 0))
        {
            return;
        }

        shape.Image = GetDashValues(
            options.Dash,
            length,
            startLength,
            isClosed: true,
            isReversed);
        shape.Variant |= HasDashes | HasDashesOnBorder | GetDashVariant(options.Dash, isClosed: true);
    }

    private static int GetDashVariant(in ShapeDash dash, bool isClosed)
    {
        return (dash.Cap == ShapeCap.Flat ? HasFlatDashes : 0) | (isClosed ? 0 : HasDashesWithEnds);
    }

    private static ulong GetDashValues(
        in ShapeDash dash,
        float length,
        float startLength,
        bool isClosed,
        bool isReversed)
    {
        var dashLength = Math.Max(dash.Length, 0);
        var period = dashLength + dash.GapLength;
        var dashSteps = Math.Min((int)MathF.Ceiling(dashLength / period * StepsPerPeriod), StepsPerPeriod - 1);
        var dashShare = (float)dashSteps / StepsPerPeriod;
        var fittedPeriod = GetFittedPeriod(
            dash,
            period,
            dashShare,
            length,
            isClosed);
        var offsetFromStart = isReversed ? (length / fittedPeriod) - dashShare - dash.Offset : dash.Offset;
        var offset = (startLength / fittedPeriod) + offsetFromStart;
        var offsetSteps = (int)MathF.Round((offset - MathF.Floor(offset)) * StepsPerPeriod) % StepsPerPeriod;
        return BitConverter.SingleToUInt32Bits(fittedPeriod) | ((ulong)dashSteps << DashShareShift) | ((ulong)offsetSteps << OffsetShift);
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
