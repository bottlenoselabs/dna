// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Sequential)]
internal struct Win32WindowPlacement
{
    public uint SizeBytes;
    public uint Flags;
    public uint ShowCommand;
    public Win32Point MinimizedPosition;
    public Win32Point MaximizedPosition;
    public Win32Rect NormalRect;
}
