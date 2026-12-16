// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Sprite;

[StructLayout(LayoutKind.Sequential)]
internal struct Sprite
{
    public Vector2 Position;
    public Vector2 Size;
    public Vector2 ScreenSize;
    public ulong Picture;
    public ulong Pixelated;
}
