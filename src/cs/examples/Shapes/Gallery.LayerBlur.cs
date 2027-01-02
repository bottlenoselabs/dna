// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Shapes;

internal static partial class Gallery
{
    private const int FirstShadowColumn = 4;
    private const int FirstLitColumn = 6;
    private const int FirstGlassColumn = 8;
    private const float LayerBlurPixels = 4;

    private static ReadOnlySpan<int> ShapesInBlurredLayers => [10, 16, 7, 20, 10, 16, 10, 16, 0, 13, 10, 17];

    private static void AddRowOfBlurredLayers(
        ref ShapeBatch shapes,
        ShapeGradient gradient,
        ShapeGradient borderGradient,
        float rotation)
    {
        for (var column = 0; column < ColumnCount; column++)
        {
            var shape = ShapesInBlurredLayers[column];
            var center = GetCenter(column, RowOfBlurredLayers);
            var look = CreateGradientLook(gradient, borderGradient, rotation);
            var clip = default(ShapeClip);
            var isLit = column is >= FirstLitColumn and < FirstGlassColumn;
            if (isLit)
            {
                AddShape(
                    ref shapes,
                    shape,
                    center,
                    CreateLook(0, rotation));
            }

            if (column >= FirstGlassColumn)
            {
                AddShape(
                    ref shapes,
                    shape,
                    center,
                    look);
                var clipOptions = new ShapeClipOptions { CornerRadii = new ShapeCorners(CornerRadius) };
                clip = shapes.AddClip(
                    default,
                    center + new Vector2(Radius / 2, 0),
                    new Vector2(ClipSize),
                    clipOptions);
                var background = new ShapeOptions
                {
                    Color = Color.FromHex("#16181d"u8),
                    Clip = clip
                };
                shapes.AddRectangle(
                    default,
                    center,
                    new Vector2(2 * Radius),
                    0,
                    background);
            }

            var layerOptions = new ShapeLayerOptions
            {
                Clip = clip,
                BlurPixels = LayerBlurPixels,
                IsAdded = isLit
            };
            shapes.BeginLayer(1, layerOptions);
            AddShape(
                ref shapes,
                shape,
                center,
                look);
            shapes.EndLayer();
            if (column is >= FirstShadowColumn and < FirstLitColumn)
            {
                AddShape(
                    ref shapes,
                    shape,
                    center,
                    CreateLook(0, rotation));
            }
        }
    }
}
