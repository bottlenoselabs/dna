// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework.Tests;

[NotState]
[StructLayout(LayoutKind.Sequential, Size = SizeBytes)]
internal struct TestBody
{
    public const int SizeBytes = 64;

    public int Value;
}
