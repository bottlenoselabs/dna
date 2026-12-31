// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct AppDrawJob<TDraw> : IJob
    where TDraw : unmanaged, IDrawJob
{
    public long FrameNumber { get; init; }

    public ArrayFrozen<TDraw> Draw { get; init; }

    public void Execute()
    {
        App.RunDraw(FrameNumber, Draw[0]);
    }
}
