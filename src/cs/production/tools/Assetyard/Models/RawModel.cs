// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard;

internal readonly struct RawModel
{
    public required ModelVertex[] Vertices { get; init; }

    public required ushort[] Indices { get; init; }
}
