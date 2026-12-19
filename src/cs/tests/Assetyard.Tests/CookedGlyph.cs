// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard.Tests;

internal readonly record struct CookedGlyph(
    float Advance,
    int Left,
    int Top,
    int X,
    int Y,
    int Width,
    int Height);
