// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Assetyard;

internal readonly ref struct GltfVertices
{
    public required GltfElements Positions { get; init; }

    public required GltfElements Normals { get; init; }

    public required GltfElements Colors { get; init; }

    public required Vector3 MaterialColor { get; init; }

    public int Count => Positions.Count;

    public ModelVertex Read(
        int index,
        in Matrix4x4 meshToModel,
        in Matrix4x4 normalToModel)
    {
        var normal = Vector3.TransformNormal(Normals.ReadVector(index), normalToModel);
        return new ModelVertex
        {
            Position = Vector3.Transform(Positions.ReadVector(index), meshToModel),
            Normal = Vector3.Normalize(normal),
            Color = Colors.Count == 0 ? MaterialColor : MaterialColor * Colors.ReadVector(index)
        };
    }
}
