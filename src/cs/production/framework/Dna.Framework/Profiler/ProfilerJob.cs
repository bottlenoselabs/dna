// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct ProfilerJob(
    StringInline name,
    float countPerFrame,
    float batchCountPerFrame,
    float secondsPerFrame,
    float slowestSeconds)
{
    public StringInline Name { get; } = name;

    public float CountPerFrame { get; } = countPerFrame;

    public float BatchCountPerFrame { get; } = batchCountPerFrame;

    public float SecondsPerFrame { get; } = secondsPerFrame;

    public float SlowestSeconds { get; } = slowestSeconds;
}
