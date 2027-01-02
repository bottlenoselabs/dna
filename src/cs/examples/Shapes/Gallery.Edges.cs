// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Shapes;

internal static partial class Gallery
{
    private const int FirstSoftColumn = 4;
    private const int FirstSoftClipColumn = 10;
    private const float HardEdgePixels = 0.01f;
    private const float SoftEdgePixels = 8;

    private static ReadOnlySpan<int> ShapesWithEdges => [4, 10, 16, 20, 7, 10, 11, 13, 16, 20, 5, 10];

    private static void AddRowOfEdges(
        ref ShapeBatch shapes,
        ShapeGradient gradient,
        ShapeGradient borderGradient,
        float rotation)
    {
        for (var column = 0; column < ColumnCount; column++)
        {
            var center = GetCenter(column, RowOfEdges);
            var look = column % LooksPerShape;
            var options = look == GradientLook
                ? CreateGradientLook(gradient, borderGradient, rotation)
                : CreateLook(look, rotation);
            if (column >= FirstSoftClipColumn)
            {
                var clipOptions = new ShapeClipOptions
                {
                    Rotation = -rotation,
                    EdgePixels = SoftEdgePixels
                };
                var clip = shapes.AddClip(
                    default,
                    center,
                    new Vector2(ClipSize),
                    clipOptions);
                options = options with { Clip = clip };
            }
            else
            {
                options = options with { EdgePixels = column < FirstSoftColumn ? HardEdgePixels : SoftEdgePixels };
            }

            AddShape(
                ref shapes,
                ShapesWithEdges[column],
                center,
                options);
        }
    }
}
