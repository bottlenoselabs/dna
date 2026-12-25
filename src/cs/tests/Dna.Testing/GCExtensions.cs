// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Testing;

public static class GCExtensions
{
    extension(GC)
    {
        public static long GetAllocatedBytesForCurrentThread()
        {
            return GC.GetTotalAllocatedBytes(true);
        }
    }
}
