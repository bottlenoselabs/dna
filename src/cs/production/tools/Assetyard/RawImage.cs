// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard;

internal readonly struct RawImage
{
    public int Width { get; init; }

    public int Height { get; init; }

    public byte[] Pixels { get; init; }
}
