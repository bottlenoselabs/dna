// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace System;

internal static class MathFExtensions
{
    extension(MathF)
    {
        public static (float Sin, float Cos) SinCos(float x)
        {
            return (MathF.Sin(x), MathF.Cos(x));
        }
    }
}
