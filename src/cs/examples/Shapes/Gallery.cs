// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Shapes;

internal static partial class Gallery
{
    private const int ColumnCount = 12;
    private const int LooksPerShape = 4;
    private const int GradientLook = 3;
    private const int GradientKindCount = 7;
    private const int ShapeCount = 2 * ColumnCount;
    private const int DashedRowCount = 2;
    private const int BlurredRowCount = 1;
    private const int FirstDashedRow = ShapeCount / ColumnCount * LooksPerShape;
    private const int BlurredRow = FirstDashedRow + DashedRowCount;
    private const int ClippedRowCount = 1;
    private const int ClippedRow = BlurredRow + BlurredRowCount;
    private const int BoundedRow = ClippedRow + ClippedRowCount;
    private const int BoundedRowCount = 1;
    private const int RowOfEdges = BoundedRow + BoundedRowCount;
    private const int RowOfEdgesCount = 1;
    private const int LayeredRow = RowOfEdges + RowOfEdgesCount;
    private const int LayeredRowCount = 1;
    private const int RowOfDrawnClips = LayeredRow + LayeredRowCount;
    private const int RowOfDrawnClipsCount = 1;
    private const int RowOfBlurredLayers = RowOfDrawnClips + RowOfDrawnClipsCount;
    private const int RowOfBlurredLayersCount = 1;
    private const int RowCount = RowOfBlurredLayers + RowOfBlurredLayersCount;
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
        var borderGradient = AddBorderGradient(ref shapes, false);
        Span<ShapeGradient> gradients = stackalloc ShapeGradient[GradientKindCount];
        for (var kind = 0; kind < gradients.Length; kind++)
        {
            gradients[kind] = AddGradient(ref shapes, (ShapeGradientKind)kind, false);
        }

        var seeThroughGradient = AddGradient(ref shapes, ShapeGradientKind.Linear, true);
        var seeThroughBorderGradient = AddBorderGradient(ref shapes, true);
        for (var index = 0; index < ShapeCount; index++)
        {
            var isSeeThrough = index == SeeThroughShape;
            var shapeGradient = isSeeThrough ? seeThroughGradient : gradients[index % gradients.Length];
            var shapeBorderGradient = isSeeThrough ? seeThroughBorderGradient : borderGradient;
            for (var look = 0; look < LooksPerShape; look++)
            {
                var column = index % ColumnCount;
                var row = (index / ColumnCount * LooksPerShape) + look;
                var options = look == GradientLook
                    ? CreateGradientLook(shapeGradient, shapeBorderGradient, rotation)
                    : CreateLook(look, rotation);
                AddShape(
                    ref shapes,
                    index,
                    GetCenter(column, row),
                    options);
            }
        }

        AddDashedRows(
            ref shapes,
            gradients[0],
            borderGradient,
            rotation);
        AddBlurredRow(
            ref shapes,
            gradients[0],
            borderGradient,
            rotation);
        AddClippedRow(
            ref shapes,
            gradients[0],
            borderGradient,
            rotation);
        AddBoundedRow(ref shapes, rotation);
        AddRowOfEdges(
            ref shapes,
            gradients[0],
            borderGradient,
            rotation);
        AddLayeredRow(
            ref shapes,
            gradients[0],
            borderGradient,
            rotation);
        AddRowOfDrawnClips(
            ref shapes,
            gradients[0],
            rotation);
        AddRowOfBlurredLayers(
            ref shapes,
            gradients[0],
            borderGradient,
            rotation);
    }

    private static Vector2 GetCenter(int column, int row)
    {
        return new Vector2(column - ((ColumnCount - 1) / 2f), ((RowCount - 1) / 2f) - row);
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

    private static ShapeOptions CreateGradientLook(
        ShapeGradient gradient,
        ShapeGradient borderGradient,
        float rotation)
    {
        return new ShapeOptions
        {
            Gradient = gradient,
            BorderGradient = borderGradient,
            BorderWidth = BorderWidth,
            WidthUnit = ShapeWidthUnit.Plane,
            Rotation = rotation
        };
    }

    private static ShapeGradient AddGradient(
        ref ShapeBatch shapes,
        ShapeGradientKind kind,
        bool isSeeThrough)
    {
        var blue = Color.FromHex("#4c9dff"u8);
        var pink = Color.FromHex("#ff5c8a"u8);
        var isLinear = kind == ShapeGradientKind.Linear;
        var isConical = kind == ShapeGradientKind.Conical;
        var pinkStop = new ShapeGradientStop
        {
            Position = 1 / 3f,
            Color = pink
        };
        var orangeStop = new ShapeGradientStop
        {
            Position = 2 / 3f,
            Color = Color.FromHex("#ffb454"u8)
        };
        ReadOnlySpan<ShapeGradientStop> stops = [pinkStop, orangeStop];
        var endColor = isConical ? blue : pink;
        var gradient = new ShapeGradientOptions
        {
            Kind = kind,
            Repeat = GetRepeat(kind),
            Start = isLinear ? new Vector2(-Radius, 0) : Vector2.Zero,
            End = new Vector2(isLinear ? Radius : Radius / 2, 0),
            StartColor = isSeeThrough ? Fade(blue) : blue,
            EndColor = isSeeThrough ? Fade(endColor) : endColor,
            IsOnShape = true
        };
        return shapes.AddGradient(isConical ? stops : default, gradient);
    }

    private static ShapeGradientRepeat GetRepeat(ShapeGradientKind kind)
    {
        return kind switch
        {
            ShapeGradientKind.Radial => ShapeGradientRepeat.Mirror,
            ShapeGradientKind.Square or ShapeGradientKind.Cross or ShapeGradientKind.SpiralCounterclockwise => ShapeGradientRepeat.MirrorSmooth,
            _ => ShapeGradientRepeat.None
        };
    }

    private static ShapeGradient AddBorderGradient(ref ShapeBatch shapes, bool isSeeThrough)
    {
        var startColor = Color.FromHex("#ffb454"u8);
        var endColor = Color.FromHex("#fff3d6"u8);
        var gradient = new ShapeGradientOptions
        {
            Start = new Vector2(0, -Radius),
            End = new Vector2(0, Radius),
            StartColor = isSeeThrough ? Fade(startColor) : startColor,
            EndColor = isSeeThrough ? Fade(endColor) : endColor,
            IsOnShape = true
        };
        return shapes.AddGradient(gradient);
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
