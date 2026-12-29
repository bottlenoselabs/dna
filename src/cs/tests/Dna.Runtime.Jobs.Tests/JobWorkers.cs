// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime.Tests;

internal static class JobWorkers
{
    public static void WaitUntilStarted(int workerCount)
    {
        while (Jobs.StartedWorkerCount < workerCount)
        {
            Thread.Sleep(1);
        }
    }
}
