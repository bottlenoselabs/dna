// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard;

internal sealed class GltfNode
{
    public int? Mesh { get; init; }

    public int[]? Children { get; init; }

    public float[]? Matrix { get; init; }

    public float[]? Translation { get; init; }

    public float[]? Rotation { get; init; }

    public float[]? Scale { get; init; }
}
