// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Sequential, Size = SizeBytes)]
internal struct ProfilerThread
{
    public const int SizeBytes = 128;

    public long EventCount;
}
