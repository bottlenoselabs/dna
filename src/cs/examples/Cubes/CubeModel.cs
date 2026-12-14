// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Cubes;

internal static class CubeModel
{
    public const int VertexCount = FaceCount * VerticesPerFace;
    public const int IndexCount = FaceCount * IndicesPerFace;

    private const int FaceCount = 6;
    private const int VerticesPerFace = 4;
    private const int IndicesPerFace = 6;

    private static ReadOnlySpan<byte> FaceIndices => [0, 1, 2, 2, 1, 3];

    public static void CopyTo(Span<CubeVertex> vertices, Span<ushort> indices)
    {
        for (var face = 0; face < FaceCount; face++)
        {
            var side = (face & 1) == 0 ? 1f : -1f;
            var axis = face / 2;
            var normal = GetAxis(axis) * side;
            var right = GetAxis((axis + 1) % 3);
            var up = GetAxis((axis + 2) % 3);
            var color = (normal + new Vector3(1.5f)) / 2.5f;
            var firstVertex = face * VerticesPerFace;
            for (var corner = 0; corner < VerticesPerFace; corner++)
            {
                var x = (corner & 1) == 0 ? -1f : 1f;
                var y = (corner & 2) == 0 ? -1f : 1f;
                vertices[firstVertex + corner] = new CubeVertex
                {
                    Position = new Vector4(normal + (right * x) + (up * y), 1),
                    Color = new Vector4(color, 1)
                };
            }

            for (var i = 0; i < IndicesPerFace; i++)
            {
                indices[(face * IndicesPerFace) + i] = (ushort)(firstVertex + FaceIndices[i]);
            }
        }
    }

    private static Vector3 GetAxis(int axis)
    {
        return axis switch
        {
            0 => Vector3.UnitX,
            1 => Vector3.UnitY,
            _ => Vector3.UnitZ
        };
    }
}
