// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly ref struct WindowOptions
{
    public ReadOnlySpan<byte> Title { get; init; }

    public int Width { get; init; }

    public int Height { get; init; }
}
