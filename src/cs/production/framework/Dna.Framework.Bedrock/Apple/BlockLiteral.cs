// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Sequential)]
internal struct BlockLiteral
{
    public const int IsGlobal = 1 << 28;

    public nint Class;
    public int Flags;
    public int Reserved;
    public void* Invoke;
    public BlockDescriptor* Descriptor;
    public void* Context;
}
