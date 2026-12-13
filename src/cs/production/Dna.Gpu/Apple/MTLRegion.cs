// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Gpu.Apple;

[AllowCopy]
[StructLayout(LayoutKind.Sequential)]
internal struct MTLRegion
{
    public nuint X;
    public nuint Y;
    public nuint Z;
    public nuint Width;
    public nuint Height;
    public nuint Depth;
}
