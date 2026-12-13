// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Gpu.Apple;

[StructLayout(LayoutKind.Sequential)]
internal struct CommandPoolState
{
    public nint Allocator;
    public nint CommandBuffer;
    public nint ArgumentTable;
    public nint Encoder;
}
