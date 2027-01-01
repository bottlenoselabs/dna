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

    private static ReadOnlySpan<int> DashedShapes => [6, 6, 17, 18, 19, 20, 22, 23, 14, 15, 6, 19];

    private static void AddDashedRow(
        ref ShapeBatch shapes,
        ShapeGradient gradient,
        ShapeGradient borderGradient,
        float rotation)
    {
        for (var column = 0; column < ColumnCount; column++)
        {
            var look = column % LooksPerShape;
            var options = look == GradientLook
                ? CreateGradientLook(gradient, borderGradient, rotation)
                : CreateLook(look, rotation);
            AddShape(
                ref shapes,
                DashedShapes[column],
                GetCenter(column, RowCount - 1),
                options with { Dash = CreateDash(column, rotation) });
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
