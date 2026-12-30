// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class JobWorkers
{
    public static void WaitUntilStarted(int workerCount)
    {
        do
        {
            Thread.Sleep(1);
        }
        while (Jobs.StartedWorkerThreadCount < workerCount);
    }
}
