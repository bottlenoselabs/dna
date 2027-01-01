// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal ref struct DiagnosticsLine
{
    public ReadOnlySpan<byte> Message;
    public ReadOnlySpan<byte> Source;
    public ReadOnlySpan<byte> SourceLine;
    public LocalTime Time;
    public LogLevel Level;
}
