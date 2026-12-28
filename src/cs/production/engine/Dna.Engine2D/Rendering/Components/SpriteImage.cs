// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public readonly struct SpriteImage
{
    internal SpriteImage(
        int number,
        int width,
        int height)
    {
        Number = number;
        Width = width;
        Height = height;
    }

    public int Number { get; }

    public int Width { get; }

    public int Height { get; }
}
