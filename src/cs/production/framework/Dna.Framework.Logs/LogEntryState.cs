// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct LogEntryState
{
    public LocalTime Time;
    public long TextStart;
    public int TextLength;
    public int Count;
    public LogLevel Level;
    public int CallSite;
}
