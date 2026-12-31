// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct UiFrameDrawer
{
    internal ShapeFrameDrawer Shapes { get; init; }

    public void Draw(GpuCommands commands)
    {
        Shapes.Draw(commands);
    }
}
