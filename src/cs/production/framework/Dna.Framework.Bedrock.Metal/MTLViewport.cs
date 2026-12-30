// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
[StructLayout(LayoutKind.Sequential)]
internal struct MTLViewport
{
    public double X;
    public double Y;
    public double Width;
    public double Height;
    public double NearDepth;
    public double FarDepth;
}
