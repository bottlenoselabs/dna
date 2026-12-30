// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class TestGpu
{
    public static bool Draws => GpuDevice.Api != GpuApi.None;

    public static void SkipUnlessItDraws()
    {
        Assert.SkipUnless(Draws, "The tests run without a GPU, so nothing is drawn or computed.");
    }
}
