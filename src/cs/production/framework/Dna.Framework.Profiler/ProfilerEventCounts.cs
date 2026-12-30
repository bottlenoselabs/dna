// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[ArrayFixed<long>(Length)]
internal partial struct ProfilerEventCounts
{
    public const int Length = ProfilerThreads.Length;
}
