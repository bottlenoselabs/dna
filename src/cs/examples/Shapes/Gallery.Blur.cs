// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Shapes;

internal static partial class Gallery
{
    private const int FirstGlowColumn = 7;
    private const float Blur = 0.04f;
    private const float GlowBlur = 0.06f;

    private static ReadOnlySpan<int> BlurredShapes => [0, 1, 2, 3, 4, 5, 6, 0, 2, 4, 5, 6];

    private static void AddBlurredRow(
        ref ShapeBatch shapes,
        ShapeGradient gradient,
        ShapeGradient borderGradient,
        float rotation)
    {
        for (var column = 0; column < ColumnCount; column++)
        {
            var center = GetCenter(column, BlurredRow);
            var shape = BlurredShapes[column];
            if (column >= FirstGlowColumn)
            {
                var glow = new ShapeOptions
                {
                    Color = Color.FromHex("#ffb454"u8),
                    WidthUnit = ShapeWidthUnit.Plane,
                    Rotation = rotation,
                    Blur = GlowBlur
                };
                AddShape(
                    ref shapes,
                    shape,
                    center,
                    glow);
                AddShape(
                    ref shapes,
                    shape,
                    center,
                    CreateLook(0, rotation));
                continue;
            }

            var look = column % LooksPerShape;
            var options = look == GradientLook
                ? CreateGradientLook(gradient, borderGradient, rotation)
                : CreateLook(look, rotation);
            AddShape(
                ref shapes,
                shape,
                center,
                options with { Blur = Blur });
        }
    }
}
