// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct StepJob : IJob
{
    public int* Counter { get; init; }

    public int* Before { get; init; }

    public int* OtherBefore { get; init; }

    public int* Errors { get; init; }

    public int Step { get; init; }

    public void Execute()
    {
        unsafe
        {
            var isInOrder = *Counter == Step && (Before == null || *Before == Step + 1) && (OtherBefore == null || *OtherBefore == Step + 1);
            if (!isInOrder)
            {
                _ = Interlocked.Increment(ref *Errors);
            }

            *Counter = Step + 1;
        }
    }
}
