// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

internal struct JobQueue
{
    public QueueBoundedInline<int, JobIndices> Jobs;
    public int FirstFiber;
    public int LastFiber;
    public int ReadyCount;
}
