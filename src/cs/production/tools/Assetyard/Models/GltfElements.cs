// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Numerics;

namespace bottlenoselabs.Assetyard;

internal readonly ref struct GltfElements
{
    public required ReadOnlySpan<byte> Bytes { get; init; }

    public required int Stride { get; init; }

    public required int Count { get; init; }

    public required int ComponentType { get; init; }

    public required int ComponentCount { get; init; }

    public uint ReadIndex(int element)
    {
        var bytes = Bytes[(element * Stride)..];
        return ComponentType switch
        {
            GltfComponentType.UInt8 => bytes[0],
            GltfComponentType.UInt16 => BinaryPrimitives.ReadUInt16LittleEndian(bytes),
            _ => BinaryPrimitives.ReadUInt32LittleEndian(bytes)
        };
    }

    public Vector3 ReadVector(int element)
    {
        return new Vector3(ReadNumber(element, 0), ReadNumber(element, 1), ReadNumber(element, 2));
    }

    private float ReadNumber(int element, int component)
    {
        var bytes = Bytes[((element * Stride) + (component * GltfComponentType.GetSize(ComponentType)))..];
        return ComponentType switch
        {
            GltfComponentType.UInt8 => bytes[0] / (float)byte.MaxValue,
            GltfComponentType.UInt16 => BinaryPrimitives.ReadUInt16LittleEndian(bytes) / (float)ushort.MaxValue,
            _ => BinaryPrimitives.ReadSingleLittleEndian(bytes)
        };
    }
}
