// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework.Tests;

[StructLayout(LayoutKind.Sequential)]
internal struct Instance
{
    public Vector4 Offset;
    public Vector4 Color;
}
