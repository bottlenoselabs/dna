// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct DiagnosticsEntry
{
    public LocalTime Time;
    public int TextStart;
    public int SourceBytes;
    public int MessageBytes;
    public int Count;
    public LogLevel Level;
}
