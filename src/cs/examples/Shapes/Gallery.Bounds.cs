// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Shapes;

internal static partial class Gallery
{
    private const int BoundedShapeCount = 4;

    private static void AddBoundedRow(ref ShapeBatch shapes, float rotation)
    {
        var outline = new ShapeOptions
        {
            BorderColor = Color.FromHex("#ffb454"u8),
            BorderWidth = 1
        };
        for (var column = 0; column < ColumnCount; column++)
        {
            var options = CreateLook(0, rotation + column);
            var bounds = AddBoundedShape(
                ref shapes,
                column % BoundedShapeCount,
                GetCenter(column, BoundedRow),
                options);
            shapes.AddRectangle(
                default,
                (bounds.Minimum + bounds.Maximum) / 2,
                bounds.Maximum - bounds.Minimum,
                0,
                outline);
        }
    }

    private static ShapeBounds AddBoundedShape(
        ref ShapeBatch shapes,
        int index,
        Vector2 center,
        in ShapeOptions options)
    {
        var first = center + new Vector2(-Radius / 2, -Radius / 2);
        var second = center + new Vector2(Radius / 2, -Radius / 2);
        var third = center + new Vector2(-Radius / 4, Radius / 2);
        switch (index)
        {
            case 0:
                shapes.AddTriangle(
                    default,
                    first,
                    second,
                    third,
                    CornerRadius,
                    options);
                return ShapeBounds.CreateTriangle(
                    first,
                    second,
                    third,
                    CornerRadius,
                    options);
            case 1:
                shapes.AddStar(
                    default,
                    center,
                    Radius,
                    Radius / 2,
                    5,
                    0,
                    options);
                return ShapeBounds.CreateStar(
                    center,
                    Radius,
                    Radius / 2,
                    5,
                    0,
                    options);
            case 2:
                shapes.AddPie(
                    default,
                    center,
                    Radius,
                    0,
                    1,
                    options);
                return ShapeBounds.CreatePie(
                    center,
                    Radius,
                    0,
                    1,
                    options);
            default:
                Span<Vector2> points = [third, first, second];
                var path = CreatePath(ShapeJoin.Miter, ShapeCap.Flat);
                shapes.AddPath(
                    default,
                    points,
                    CurveWidth,
                    path,
                    options);
                return ShapeBounds.CreatePath(
                    points,
                    CurveWidth,
                    path,
                    options);
        }
    }
}
