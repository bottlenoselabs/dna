// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[ArrayFixed<ProfilerJob>(Length)]
internal partial struct ProfilerJobs
{
    public const int Length = ProfilerJobNodes.Length;
}
