// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Sequential)]
internal struct BrowserInputEvent
{
    public BrowserInputType Type;
    public int CodeLength;
    public int Button;
    public float X;
    public float Y;
    public float DeltaX;
    public float DeltaY;
}
