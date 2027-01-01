// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Shapes;

internal static partial class Gallery
{
    private const int FirstDotsColumn = ColumnCount - 2;
    private const int DashesPerTurn = 8;
    private const float DashLength = 0.14f;
    private const float FlatGapLength = 0.08f;
    private const float RoundGapLength = 0.22f;

    private static ReadOnlySpan<int> DashedPaths => [6, 6, 17, 18, 19, 20, 22, 23, 14, 15, 6, 19];

    private static ReadOnlySpan<int> DashedShapes => [0, 1, 2, 3, 4, 5, 7, 9, 10, 11, 12, 13];

    private static void AddDashedRows(
        ref ShapeBatch shapes,
        ShapeGradient gradient,
        ShapeGradient borderGradient,
        float rotation)
    {
        for (var column = 0; column < ColumnCount; column++)
        {
            var pathLook = column % LooksPerShape;
            var pathOptions = pathLook == GradientLook
                ? CreateGradientLook(gradient, borderGradient, rotation)
                : CreateLook(pathLook, rotation);
            AddShape(
                ref shapes,
                DashedPaths[column],
                GetCenter(column, FirstDashedRow),
                pathOptions with { Dash = CreateDash(column, rotation) });
            var borderLook = 1 + (column % (LooksPerShape - 1));
            var borderOptions = borderLook == GradientLook
                ? CreateGradientLook(gradient, borderGradient, rotation)
                : CreateLook(borderLook, rotation);
            AddShape(
                ref shapes,
                DashedShapes[column],
                GetCenter(column, FirstDashedRow + 1),
                borderOptions with { Dash = CreateDash(column, rotation) });
        }
    }

    private static ShapeDash CreateDash(int column, float rotation)
    {
        var hasDots = column >= FirstDotsColumn;
        var isFlat = !hasDots && column % 2 == 1;
        return new ShapeDash
        {
            Length = hasDots ? 0 : DashLength,
            GapLength = isFlat ? FlatGapLength : RoundGapLength,
            Offset = rotation / MathF.Tau * DashesPerTurn,
            Cap = isFlat ? ShapeCap.Flat : ShapeCap.Round
        };
    }
}
