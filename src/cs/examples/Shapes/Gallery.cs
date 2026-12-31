// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Shapes;

internal static partial class Gallery
{
    private const int ColumnCount = 12;
    private const int LooksPerShape = 3;
    private const int RowCount = 2 * LooksPerShape;
    private const int ShapeCount = ColumnCount * RowCount / LooksPerShape;
    private const float Radius = 0.36f;
    private const float CornerRadius = 0.06f;
    private const float Width = 0.16f;
    private const float BorderWidth = 0.04f;
    private const float ArcStart = -0.6f;
    private const float ArcEnd = 3.4f;

    public static Matrix4x4 GetWorldToClip(Vector2 imageSize)
    {
        var pixelsPerCell = Math.Min(imageSize.X / ColumnCount, imageSize.Y / RowCount);
        return Matrix4x4.CreateScale(2 * pixelsPerCell / imageSize.X, 2 * pixelsPerCell / imageSize.Y, 1);
    }

    public static void Add(ref ShapeBatch shapes, float rotation)
    {
        for (var index = 0; index < ShapeCount; index++)
        {
            for (var look = 0; look < LooksPerShape; look++)
            {
                var column = index % ColumnCount;
                var row = (index / ColumnCount * LooksPerShape) + look;
                var center = new Vector2(column - ((ColumnCount - 1) / 2f), ((RowCount - 1) / 2f) - row);
                AddShape(
                    ref shapes,
                    index,
                    center,
                    CreateLook(look, rotation));
            }
        }
    }

    private static ShapeOptions CreateLook(int look, float rotation)
    {
        var fill = Color.FromHex("#4c9dff"u8);
        var border = Color.FromHex("#ffb454"u8);
        return new ShapeOptions
        {
            Color = look == 1 ? default : fill,
            BorderColor = look == 0 ? default : border,
            BorderWidth = look == 0 ? 0 : BorderWidth,
            WidthUnit = ShapeWidthUnit.Plane,
            Rotation = rotation
        };
    }

    private static void AddShape(
        ref ShapeBatch shapes,
        int index,
        Vector2 center,
        in ShapeOptions options)
    {
        var size = new Vector2(1.6f, 1.1f) * Radius;
        switch (index)
        {
            case 0:
                shapes.AddRectangle(
                    default,
                    center,
                    size,
                    CornerRadius,
                    options);
                break;
            case 1:
                var cornerRadii = new ShapeCorners
                {
                    TopLeft = Radius / 2,
                    BottomRight = Radius / 2
                };
                shapes.AddRectangle(
                    default,
                    center,
                    size,
                    cornerRadii,
                    options);
                break;
            case 2:
                shapes.AddRectangleChamfered(
                    default,
                    center,
                    size,
                    Radius / 4,
                    options);
                break;
            case 3:
                var cornerCuts = new ShapeCorners
                {
                    TopLeft = Radius / 2,
                    BottomRight = Radius / 2
                };
                shapes.AddRectangleChamfered(
                    default,
                    center,
                    size,
                    cornerCuts,
                    options);
                break;
            case 4:
                shapes.AddCircle(
                    default,
                    center,
                    Radius,
                    options);
                break;
            case 5:
                shapes.AddEllipse(
                    default,
                    center,
                    new Vector2(Radius, Radius / 2),
                    options);
                break;
            case 6:
                var centerToEnd = new Vector2(Radius - (Width / 2), 0);
                shapes.AddLine(
                    default,
                    center - centerToEnd,
                    center + centerToEnd,
                    Width,
                    options);
                break;
            case 7:
                shapes.AddTriangle(
                    default,
                    center + new Vector2(-Radius, -Radius / 2),
                    center + new Vector2(Radius, -Radius / 2),
                    center + new Vector2(-Radius / 2, Radius),
                    0,
                    options);
                break;
            case 8:
                shapes.AddPolygon(
                    default,
                    center,
                    Radius,
                    3,
                    CornerRadius,
                    options);
                break;
            case 9:
                shapes.AddPolygon(
                    default,
                    center,
                    Radius,
                    6,
                    0,
                    options);
                break;
            case 10:
                shapes.AddStar(
                    default,
                    center,
                    Radius,
                    Radius / 2,
                    5,
                    0,
                    options);
                break;
            case 11:
                shapes.AddArc(
                    default,
                    center,
                    Radius - (Width / 2),
                    ArcStart,
                    ArcEnd,
                    Width,
                    ShapeCap.Round,
                    options);
                break;
            case 12:
                shapes.AddArc(
                    default,
                    center,
                    Radius - (Width / 2),
                    ArcStart,
                    ArcEnd,
                    Width,
                    ShapeCap.Flat,
                    options);
                break;
            case 13:
                shapes.AddPie(
                    default,
                    center,
                    Radius,
                    ArcStart,
                    ArcEnd,
                    options);
                break;
            default:
                AddPath(
                    ref shapes,
                    index,
                    center,
                    options);
                break;
        }
    }
}
