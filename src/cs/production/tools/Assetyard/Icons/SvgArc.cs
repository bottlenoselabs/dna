// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Assetyard;

internal readonly struct SvgArc
{
    public Vector2 From { get; init; }

    public Vector2 To { get; init; }

    public Vector2 Radii { get; init; }

    public float TurnRadians { get; init; }

    public bool IsLarge { get; init; }

    public bool IsClockwise { get; init; }
}
