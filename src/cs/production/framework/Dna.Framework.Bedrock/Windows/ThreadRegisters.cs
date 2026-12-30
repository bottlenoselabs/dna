// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Explicit, Size = 1232)]
internal struct ThreadRegisters
{
    public const int Alignment = 16;

    [FieldOffset(152)]
    public safe nint Stack;

    [FieldOffset(248)]
    public safe nint Instruction;
}
