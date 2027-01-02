// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;
using System.Text;

namespace bottlenoselabs.Assetyard.Tests;

internal static class GlbWriter
{
    public const string Triangle = """
        {
          "scene": 0,
          "scenes": [{"nodes": [0]}],
          "nodes": [{"mesh": 0}],
          "meshes": [{"primitives": [{"attributes": {"POSITION": 0, "NORMAL": 1}, "indices": 2, "material": 0}]}],
          "materials": [{"pbrMetallicRoughness": {"baseColorFactor": [0.5, 0.25, 1, 1]}}],
          "accessors": [
            {"bufferView": 0, "componentType": 5126, "count": 3, "type": "VEC3"},
            {"bufferView": 1, "componentType": 5126, "count": 3, "type": "VEC3"},
            {"bufferView": 2, "componentType": 5123, "count": 3, "type": "SCALAR"}
          ],
          "bufferViews": [
            {"buffer": 0, "byteOffset": 0, "byteLength": 36},
            {"buffer": 0, "byteOffset": 36, "byteLength": 36},
            {"buffer": 0, "byteOffset": 72, "byteLength": 6}
          ],
          "buffers": [{"byteLength": 80}, {"byteLength": 80}]
        }
        """;

    public static byte[] TriangleData { get; } = CreateData(
        [1, 2, 3, 4, 5, 6, 7, 8, 10],
        [0, 0, 1, 0, 1, 0, 1, 0, 0],
        [0, 1, 2, 0]);

    public static byte[] CreateData(
        float[] positions,
        float[] normals,
        ushort[] indices)
    {
        return
        [
            .. MemoryMarshal.AsBytes(positions.AsSpan()),
            .. MemoryMarshal.AsBytes(normals.AsSpan()),
            .. MemoryMarshal.AsBytes(indices.AsSpan())
        ];
    }

    public static byte[] Write(string json, byte[] data)
    {
        var text = Encoding.UTF8.GetBytes(json);
        return Write(2, ("JSON", text), ("BIN\0", data));
    }

    public static byte[] Write(uint version, params (string Type, byte[] Data)[] chunks)
    {
        using var glb = new MemoryStream();
        glb.Write("glTF"u8);
        glb.Write(BitConverter.GetBytes(version));
        glb.Write(BitConverter.GetBytes(12 + chunks.Sum(chunk => 8 + chunk.Data.Length)));
        foreach (var (type, data) in chunks)
        {
            glb.Write(BitConverter.GetBytes(data.Length));
            glb.Write(Encoding.ASCII.GetBytes(type));
            glb.Write(data);
        }

        return glb.ToArray();
    }
}
