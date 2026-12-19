// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard;

internal sealed class IconShape
{
    public List<IconSubpath> Subpaths { get; } = [];

    public bool IsFilled { get; set; }

    public float StrokeWidth { get; set; }
}
