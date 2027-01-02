// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard;

internal sealed class GltfPrimitive
{
    public const int Triangles = 4;

    public int Mode { get; init; } = Triangles;

    public Dictionary<string, int>? Attributes { get; init; }

    public int? Indices { get; init; }

    public int? Material { get; init; }

    public object?[]? Targets { get; init; }
}
