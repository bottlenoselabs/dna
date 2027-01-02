// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Assetyard;

internal readonly struct ModelVertex
{
    public required Vector3 Position { get; init; }

    public required Vector3 Normal { get; init; }

    public required Vector3 Color { get; init; }
}
