// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Numerics;

namespace bottlenoselabs.Assetyard;

internal static class ModelCooker
{
    public const string CookedExtension = ".model3d";
    public const int CookedVersion = 1;
    public const int HeaderSize = (3 * sizeof(int)) + (2 * VectorSize);
    public const int VertexSize = 3 * VectorSize;

    private const string RawExtension = ".glb";
    private const int VectorSize = 3 * sizeof(float);

    public static bool IsModel(string path)
    {
        return path.EndsWith(RawExtension, StringComparison.OrdinalIgnoreCase);
    }

    public static bool Cook(string rawPath, string cookedPath)
    {
        if (!ModelReader.TryRead(File.ReadAllBytes(rawPath), out var model, out var problem))
        {
            CookProblems.Write($"assetyard: The model '{rawPath}' {problem}.");
            return false;
        }

        File.WriteAllBytes(cookedPath, Write(model));
        return true;
    }

    private static byte[] Write(in RawModel model)
    {
        var indicesOffset = HeaderSize + (model.Vertices.Length * VertexSize);
        var bytes = new byte[indicesOffset + (model.Indices.Length * sizeof(ushort))];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, CookedVersion);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4), model.Vertices.Length);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(8), model.Indices.Length);
        var least = new Vector3(float.PositiveInfinity);
        var most = new Vector3(float.NegativeInfinity);
        for (var index = 0; index < model.Vertices.Length; index++)
        {
            ref readonly var vertex = ref model.Vertices[index];
            least = Vector3.Min(least, vertex.Position);
            most = Vector3.Max(most, vertex.Position);
            var cooked = bytes.AsSpan(HeaderSize + (index * VertexSize), VertexSize);
            WriteVector(cooked, vertex.Position);
            WriteVector(cooked[VectorSize..], vertex.Normal);
            WriteVector(cooked[(2 * VectorSize)..], vertex.Color);
        }

        WriteVector(bytes.AsSpan(12), least);
        WriteVector(bytes.AsSpan(12 + VectorSize), most);
        for (var index = 0; index < model.Indices.Length; index++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(indicesOffset + (index * sizeof(ushort))), model.Indices[index]);
        }

        return bytes;
    }

    private static void WriteVector(Span<byte> bytes, Vector3 vector)
    {
        BinaryPrimitives.WriteSingleLittleEndian(bytes, vector.X);
        BinaryPrimitives.WriteSingleLittleEndian(bytes[4..], vector.Y);
        BinaryPrimitives.WriteSingleLittleEndian(bytes[8..], vector.Z);
    }
}
