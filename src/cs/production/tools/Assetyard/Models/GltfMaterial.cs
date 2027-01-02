// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard;

internal sealed class GltfMaterial
{
    public const string Solid = "OPAQUE";

    public string AlphaMode { get; init; } = Solid;

    public float[]? EmissiveFactor { get; init; }

    public GltfMaterialColor? PbrMetallicRoughness { get; init; }
}
