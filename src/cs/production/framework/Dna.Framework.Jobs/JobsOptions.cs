// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public struct JobsOptions
{
    public JobsOptions()
    {
    }

    public int? WorkerThreadCount { get; set; }

    public int MaximumFiberCount { get; set; } = Jobs.DefaultFiberCount;
}
