// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Assetyard;

internal static class TrueTypeOutline
{
    private const int HeaderSize = 10;
    private const int IsOnCurve = 0x01;
    private const int XIsAByte = 0x02;
    private const int YIsAByte = 0x04;
    private const int IsRepeated = 0x08;
    private const int XIsSameOrPositive = 0x10;
    private const int YIsSameOrPositive = 0x20;
    private const int OffsetsAreWords = 0x0001;
    private const int IsPlacedByOffsets = 0x0002;
    private const int HasMoreParts = 0x0020;
    private const int IsScaled = 0x0008 | 0x0040 | 0x0080;
    private const int DeepestPart = 8;
    private const int FewestPoints = 3;
    private const int MostLinesPerCurve = 64;
    private const float EmsOffTheCurve = 0.00025f;

    public static bool TryRead(
        TrueTypeFont font,
        int glyph,
        Shape shape,
        out string problem)
    {
        shape.IsFilled = true;
        var isRead = TryAdd(
            font,
            glyph,
            Vector2.Zero,
            0,
            shape,
            out problem);
        if (isRead && font.Bytes.IsCutShort)
        {
            problem = "is cut short or damaged";
            return false;
        }

        return isRead;
    }

    public static Subpath CreateSubpath(
        ReadOnlySpan<Vector2> points,
        ReadOnlySpan<byte> flags,
        float linesOffTheCurve)
    {
        var firstOnCurve = -1;
        for (var index = 0; index < points.Length && firstOnCurve < 0; index++)
        {
            firstOnCurve = (flags[index] & IsOnCurve) != 0 ? index : -1;
        }

        var hasStart = firstOnCurve >= 0;
        var start = hasStart ? points[firstOnCurve] : (points[0] + points[^1]) / 2;
        var firstAfterStart = hasStart ? firstOnCurve + 1 : 0;
        var countAfterStart = hasStart ? points.Length - 1 : points.Length;
        var subpath = new Subpath { IsClosed = true };
        subpath.Points.Add(start);
        var current = start;
        var control = Vector2.Zero;
        var hasControl = false;
        for (var step = 0; step < countAfterStart; step++)
        {
            var index = (firstAfterStart + step) % points.Length;
            var point = points[index];
            var isOnCurve = (flags[index] & IsOnCurve) != 0;
            var curveEnd = isOnCurve ? point : (control + point) / 2;
            if (hasControl)
            {
                AddCurve(
                    subpath,
                    current,
                    control,
                    curveEnd,
                    linesOffTheCurve);
                current = curveEnd;
            }
            else if (isOnCurve)
            {
                subpath.Points.Add(point);
                current = point;
            }

            control = point;
            hasControl = !isOnCurve;
        }

        if (hasControl)
        {
            AddCurve(
                subpath,
                current,
                control,
                start,
                linesOffTheCurve);
            subpath.Points.RemoveAt(subpath.Points.Count - 1);
        }

        return subpath;
    }

    private static bool TryAdd(
        TrueTypeFont font,
        int glyph,
        Vector2 offset,
        int depth,
        Shape shape,
        out string problem)
    {
        if (glyph < 0 || glyph >= font.GlyphCount || depth > DeepestPart)
        {
            problem = "has a glyph made of parts that aren't its glyphs, or that are more than 8 deep";
            return false;
        }

        problem = string.Empty;
        var outline = font.GetOutlineOffset(glyph);
        if (outline == font.GetOutlineOffset(glyph + 1))
        {
            return true;
        }

        int contourCount = font.Bytes.ReadInt16(outline);
        if (contourCount < 0)
        {
            return TryAddParts(
                font,
                outline + HeaderSize,
                offset,
                depth,
                shape,
                out problem);
        }

        AddContours(
            font,
            outline + HeaderSize,
            contourCount,
            offset,
            shape);
        return true;
    }

    private static bool TryAddParts(
        TrueTypeFont font,
        int cursor,
        Vector2 offset,
        int depth,
        Shape shape,
        out string problem)
    {
        var bytes = font.Bytes;
        var hasMore = true;
        while (hasMore)
        {
            int flags = bytes.ReadUInt16(cursor);
            int part = bytes.ReadUInt16(cursor + 2);
            cursor += 4;
            if ((flags & IsPlacedByOffsets) == 0)
            {
                problem = "has a glyph whose parts are placed by matching points, which isn't read";
                return false;
            }

            if ((flags & IsScaled) != 0)
            {
                problem = "has a glyph whose parts are scaled or turned, which isn't read";
                return false;
            }

            Vector2 partOffset;
            if ((flags & OffsetsAreWords) != 0)
            {
                partOffset = new Vector2(bytes.ReadInt16(cursor), bytes.ReadInt16(cursor + 2));
                cursor += 4;
            }
            else
            {
                partOffset = new Vector2(bytes.ReadSByte(cursor), bytes.ReadSByte(cursor + 1));
                cursor += 2;
            }

            if (!TryAdd(
                font,
                part,
                offset + partOffset,
                depth + 1,
                shape,
                out problem))
            {
                return false;
            }

            hasMore = (flags & HasMoreParts) != 0;
        }

        problem = string.Empty;
        return true;
    }

    private static void AddContours(
        TrueTypeFont font,
        int contourEnds,
        int contourCount,
        Vector2 offset,
        Shape shape)
    {
        var bytes = font.Bytes;
        var pointCount = contourCount == 0 ? 0 : bytes.ReadUInt16(contourEnds + ((contourCount - 1) * sizeof(ushort))) + 1;
        var instructionsOffset = contourEnds + (contourCount * sizeof(ushort));
        var cursor = instructionsOffset + sizeof(ushort) + bytes.ReadUInt16(instructionsOffset);
        var flags = new byte[pointCount];
        var point = 0;
        while (point < pointCount)
        {
            var flag = bytes.ReadByte(cursor++);
            var repeatCount = (flag & IsRepeated) != 0 ? bytes.ReadByte(cursor++) : 0;
            for (var repeat = 0; repeat <= repeatCount && point < pointCount; repeat++)
            {
                flags[point++] = flag;
            }
        }

        var points = new Vector2[pointCount];
        var x = 0;
        for (point = 0; point < pointCount; point++)
        {
            x += ReadStep(
                bytes,
                ref cursor,
                (flags[point] & XIsAByte) != 0,
                (flags[point] & XIsSameOrPositive) != 0);
            points[point].X = x;
        }

        var y = 0;
        for (point = 0; point < pointCount; point++)
        {
            y += ReadStep(
                bytes,
                ref cursor,
                (flags[point] & YIsAByte) != 0,
                (flags[point] & YIsSameOrPositive) != 0);
            points[point] = new Vector2(points[point].X, y) + offset;
        }

        var linesOffTheCurve = font.UnitsPerEm * EmsOffTheCurve;
        var start = 0;
        for (var contour = 0; contour < contourCount; contour++)
        {
            var end = Math.Min(bytes.ReadUInt16(contourEnds + (contour * sizeof(ushort))) + 1, pointCount);
            if (end - start >= FewestPoints)
            {
                shape.Subpaths.Add(CreateSubpath(points.AsSpan(start..end), flags.AsSpan(start..end), linesOffTheCurve));
            }

            start = Math.Max(start, end);
        }
    }

    private static int ReadStep(
        TrueTypeBytes bytes,
        ref int cursor,
        bool isAByte,
        bool isSameOrPositive)
    {
        if (isAByte)
        {
            var step = bytes.ReadByte(cursor++);
            return isSameOrPositive ? step : -step;
        }

        if (isSameOrPositive)
        {
            return 0;
        }

        cursor += sizeof(short);
        return bytes.ReadInt16(cursor - sizeof(short));
    }

    private static void AddCurve(
        Subpath subpath,
        Vector2 start,
        Vector2 control,
        Vector2 end,
        float linesOffTheCurve)
    {
        var bend = start - (2 * control) + end;
        var lineCount = Math.Clamp((int)MathF.Ceiling(MathF.Sqrt(bend.Length() / (4 * linesOffTheCurve))), 1, MostLinesPerCurve);
        for (var line = 1; line <= lineCount; line++)
        {
            var along = (float)line / lineCount;
            var towardsControl = Vector2.Lerp(start, control, along);
            var towardsEnd = Vector2.Lerp(control, end, along);
            subpath.Points.Add(Vector2.Lerp(towardsControl, towardsEnd, along));
        }
    }
}
