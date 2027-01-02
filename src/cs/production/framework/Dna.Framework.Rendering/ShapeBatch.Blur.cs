// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public partial struct ShapeBatch
{
    private const int IsBlurred = 1 << 14;

    private static bool CanBlur(in ShapeOptions options)
    {
        if (!(options.Blur > 0) || (options.Dash.IsSolid && !(options.EdgePixels > 0)))
        {
            return true;
        }

        Checks.Fail("A shape with a Blur can't have a Dash or EdgePixels."u8);
        return false;
    }

    private static bool IsSharp(in ShapeOptions options)
    {
        if (!(options.Blur > 0))
        {
            return true;
        }

        Checks.Fail("Only rectangles, circles, ellipses and lines can have a Blur."u8);
        return false;
    }

    private static void SetBlur(ref Shape shape, in ShapeOptions options)
    {
        if (!(options.Blur > 0))
        {
            return;
        }

        shape.Deviation = options.Blur;
        shape.Variant |= IsBlurred;
    }
}
