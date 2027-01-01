// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Shapes;

internal static partial class Gallery
{
    private const int FirstNestedClipColumn = 8;
    private const float ClipSize = 1.3f * Radius;

    private static ReadOnlySpan<int> ClippedShapes => [0, 5, 10, 13, 15, 17, 19, 22, 4, 10, 16, 20];

    private static void AddClippedRow(
        ref ShapeBatch shapes,
        ShapeGradient gradient,
        ShapeGradient borderGradient,
        float rotation)
    {
        for (var column = 0; column < ColumnCount; column++)
        {
            var center = GetCenter(column, ClippedRow);
            var isCircle = column % 2 == 1;
            var clipOptions = new ShapeClipOptions
            {
                CornerRadii = new ShapeCorners(isCircle ? ClipSize / 2 : CornerRadius),
                Rotation = -rotation
            };
            var clip = shapes.AddClip(
                default,
                center,
                new Vector2(ClipSize),
                clipOptions);
            if (column >= FirstNestedClipColumn)
            {
                clip = shapes.AddClip(
                    default,
                    center + new Vector2(Radius / 2, 0),
                    new Vector2(ClipSize),
                    new ShapeClipOptions { Inside = clip });
            }

            var look = column % LooksPerShape;
            var options = look == GradientLook
                ? CreateGradientLook(gradient, borderGradient, rotation)
                : CreateLook(look, rotation);
            AddShape(
                ref shapes,
                ClippedShapes[column],
                center,
                options with { Clip = clip });
        }
    }
}
