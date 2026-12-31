// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct SlowDrawing : IDrawJob
{
    public static float BudgetShare => 0.25f;

    public void Draw(in DrawFrame frame)
    {
        _ = Jobs.ScheduleBatches(default(SlowJob), 1, 1);
    }
}
