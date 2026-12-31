// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    internal const float DefaultSafeAreaPercent = 90;

    public static GpuViewport GetSafeArea(in GpuViewport area)
    {
        var margin = GetSafeAreaMargin(area.Size);
        return new GpuViewport
        {
            Position = area.Position + margin,
            Size = area.Size - (margin * 2)
        };
    }

    internal static Vector2 GetSafeAreaMargin(Vector2 size)
    {
        return size * ((100 - State.SafeAreaPercent) / 200);
    }
}
