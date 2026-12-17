// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct JobResult<TResult>
    where TResult : unmanaged
{
    private readonly Job _job;
    private readonly int _record;
    private readonly int _generation;

    internal JobResult(
        Job job,
        int record,
        int generation)
    {
        _job = job;
        _record = record;
        _generation = generation;
    }

    public Job Job => _job;

    public bool IsDone => _job.IsDone;

    public void Wait()
    {
        _job.Wait();
    }

    public TResult TakeResult()
    {
        _job.Wait();
        return Jobs.TakeResult<TResult>(_record, _generation);
    }
}
