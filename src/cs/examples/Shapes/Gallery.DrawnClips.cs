// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Shapes;

internal static partial class Gallery
{
    private const int FirstHollowClipColumn = 8;

    private static ReadOnlySpan<int> ShapesInClips => [10, 10, 17, 17, 4, 4, 20, 20, 10, 16, 4, 20];

    private static void AddRowOfDrawnClips(
        ref ShapeBatch shapes,
        ShapeGradient gradient,
        float rotation)
    {
        for (var column = 0; column < ColumnCount; column++)
        {
            var center = GetCenter(column, RowOfDrawnClips);
            var hole = default(ShapeClip);
            if (column >= FirstHollowClipColumn)
            {
                var holeOptions = new ShapeClipOptions
                {
                    Rotation = -rotation,
                    IsInverted = true
                };
                hole = shapes.AddClip(
                    default,
                    center,
                    new Vector2(Radius / 2),
                    holeOptions);
            }

            var clipOptions = new ShapeClipDrawnOptions
            {
                Inside = hole,
                IsInverted = column % 2 == 1
            };
            shapes.BeginClip(clipOptions);
            AddShape(
                ref shapes,
                ShapesInClips[column],
                center,
                CreateLook(0, rotation));
            var cardOptions = new ShapeOptions
            {
                Gradient = gradient,
                Clip = shapes.EndClip()
            };
            shapes.AddRectangle(
                default,
                center,
                new Vector2(2 * Radius),
                CornerRadius,
                cardOptions);
        }
    }
}
