// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework.Tests;

[StructLayout(LayoutKind.Sequential)]
internal struct Numbers
{
    public GpuSpan<uint> Values;
    public GpuSpan<Vector4> Vertices;
    public ulong Texture;
    public uint Added;
}
