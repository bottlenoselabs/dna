// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[InlineArray(Length)]
internal struct ProfilerJobNodes
{
    public const int Length = Profiler.MaximumJobCount + 1;

    private ProfilerJobNode _element;
}
