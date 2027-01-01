// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct LogEntry
{
    public LocalTime Time { get; init; }

    public LogLevel Level { get; init; }

    public int Count { get; init; }

    public MemoryCallSite CallSite { get; init; }

    public int MessageBytes { get; init; }
}
