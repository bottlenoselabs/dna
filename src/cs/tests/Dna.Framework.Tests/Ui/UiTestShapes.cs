// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class UiTestShapes
{
    extension(Shape shape)
    {
        public Vector2 ShapeTopLeft => shape.Center - shape.HalfSize;

        public Vector2 ShapeBottomRight => shape.Center + shape.HalfSize;

        public Vector2 TopLeft => Vector2.Max(shape.ShapeTopLeft, shape.ClipMinimum);

        public Vector2 BottomRight => Vector2.Min(shape.ShapeBottomRight, shape.ClipMaximum);
    }
}
