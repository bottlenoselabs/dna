// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[StructLayout(LayoutKind.Sequential)]
internal struct SpriteInstance
{
    public const int Size = 56;

    public Vector2 AcrossWidth;
    public Vector2 UpHeight;
    public Vector2 Middle;
    public Vector2 SourceMinimum;
    public Vector2 SourceMaximum;
    public float Depth;
    public float GlowShare;
    public ulong Picture;
}
