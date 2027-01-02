// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Shapes;

internal static partial class Gallery
{
    private const int FirstNestedColumn = 8;
    private const float LayerOpacity = 0.4f;

    private static ReadOnlySpan<int> ShapesInLayers => [0, 16, 10, 4, 20, 13, 8, 11, 0, 16, 10, 4];

    private static void AddLayeredRow(
        ref ShapeBatch shapes,
        ShapeGradient gradient,
        ShapeGradient borderGradient,
        float rotation)
    {
        for (var column = 0; column < ColumnCount; column++)
        {
            var center = GetCenter(column, LayeredRow);
            var clipOptions = new ShapeClipOptions { Rotation = -rotation };
            var clip = shapes.AddClip(
                default,
                center,
                new Vector2(ClipSize),
                clipOptions);
            var isNested = column >= FirstNestedColumn;
            shapes.BeginLayer(isNested ? 1 : LayerOpacity, new ShapeLayerOptions { Clip = isNested ? clip : default });
            AddShape(
                ref shapes,
                ShapesInLayers[column],
                center,
                CreateGradientLook(gradient, borderGradient, rotation));
            shapes.BeginLayer(isNested ? LayerOpacity : 1);
            AddShape(
                ref shapes,
                ShapesInLayers[ColumnCount - 1 - column],
                center,
                CreateLook(2, -rotation));
            shapes.EndLayer();
            shapes.EndLayer();
        }
    }
}
