// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[StructLayout(LayoutKind.Explicit)]
internal struct ExceptionRecord
{
    [FieldOffset(0)]
    public safe uint Code;

    [FieldOffset(16)]
    public safe nint Address;
}
