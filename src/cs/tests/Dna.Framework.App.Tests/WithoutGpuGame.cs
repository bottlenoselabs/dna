// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct WithoutGpuGame : IApp
{
    public const int WithoutGpu = 40;
    public const int WithGpu = 41;

    public static int Run()
    {
        Log.Info("The game has {0} worker threads."u8, Jobs.WorkerThreadCount);
        while (App.BeginFrame(out var frame))
        {
            frame.End();
        }

        return GpuDevice.Api == GpuApi.None ? WithoutGpu : WithGpu;
    }
}
