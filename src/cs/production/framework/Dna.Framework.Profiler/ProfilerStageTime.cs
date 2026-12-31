// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct ProfilerStageTime
{
    public long StartTicks;
    public long EndTicks;

    public readonly bool IsTimed => EndTicks != 0;
}
