// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Sequential, Pack = 1, Size = SizeBytes)]
internal struct Win32DisplayTiming
{
    public const int SizeBytes = 292;

    public uint Size;
    public uint RefreshRateNumerator;
    public uint RefreshRateDenominator;
}
