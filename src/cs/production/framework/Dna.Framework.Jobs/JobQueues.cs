// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[ArrayFixed<JobQueue>(Length)]
internal partial struct JobQueues
{
    public const int Length = (int)JobPriority.AnyFrame + 1;
}
