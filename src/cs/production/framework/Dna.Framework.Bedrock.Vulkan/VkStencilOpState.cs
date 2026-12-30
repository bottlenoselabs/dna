// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
[StructLayout(LayoutKind.Sequential)]
internal struct VkStencilOpState
{
    public uint FailOp;
    public uint PassOp;
    public uint DepthFailOp;
    public uint CompareOp;
    public uint CompareMask;
    public uint WriteMask;
    public uint Reference;
}
