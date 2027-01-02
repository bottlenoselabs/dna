// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct ShapeBatchOptions
{
    public GpuPixelFormat ColorFormat { get; init; }

    public bool IsMultisampled { get; init; }

    public GpuCompare DepthCompare { get; init; }

    public int MaximumShapeCount { get; init; }

    public int MaximumPlaneCount { get; init; }

    public int MaximumClipCount { get; init; }

    public int MaximumGradientCount { get; init; }

    public int MaximumGradientStopCount { get; init; }

    public int MaximumLayerCount { get; init; }
}
