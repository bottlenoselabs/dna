// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Explicit)]
internal struct SignalRegisters
{
    [FieldOffset(248)]
    public safe nint Frame;

    [FieldOffset(256)]
    public safe nint ReturnAddress;

    [FieldOffset(272)]
    public safe nint Instruction;
}
