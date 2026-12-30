// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct JobSignal
{
    internal JobSignal(Job job)
    {
        Job = job;
    }

    public Job Job { get; }

    public bool IsSent => Job.IsDone;

    public void Send()
    {
        Jobs.Send(Job);
    }
}
